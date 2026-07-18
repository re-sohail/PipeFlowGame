#!/usr/bin/env python3
"""
stdio MCP bridge -> Blender's official MCP add-on (lab_blender_org/mcp).

The add-on exposes a raw TCP socket speaking null-byte-delimited JSON
({"type":"execute","code":...,"strict_json":bool}), not MCP JSON-RPC.
Claude Code speaks MCP over stdio. This translates between the two.

Zero dependencies (stdlib only) so it runs without uv/pipx.

Register with:
  claude mcp add blender -- python3 /path/to/blender_mcp_bridge.py
"""

import json
import os
import socket
import sys

HOST = os.environ.get("BLENDER_MCP_HOST", "127.0.0.1")
PORT = int(os.environ.get("BLENDER_MCP_PORT", "9876"))
TIMEOUT = float(os.environ.get("BLENDER_MCP_TIMEOUT", "3600"))

PROTOCOL_VERSION = "2024-11-05"

TOOLS = [
    {
        "name": "blender_execute",
        "description": (
            "Execute Python inside the running Blender instance and return its result. "
            "The code MUST assign a dict to a variable named `result` "
            "(e.g. `result = {\"objects\": [o.name for o in bpy.data.objects]}`); "
            "that dict is returned. Anything printed is captured as stdout. "
            "`bpy` must be imported by the code itself."
        ),
        "inputSchema": {
            "type": "object",
            "properties": {
                "code": {
                    "type": "string",
                    "description": "Python source to run in Blender. Must set `result` to a dict.",
                }
            },
            "required": ["code"],
        },
    }
]


def blender_execute(code, strict_json=False):
    """Send code to the Blender add-on socket, return the decoded response dict."""
    s = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
    s.settimeout(TIMEOUT)
    try:
        s.connect((HOST, PORT))
        req = json.dumps({"type": "execute", "code": code, "strict_json": strict_json})
        s.sendall(req.encode() + b"\x00")
        buf = b""
        while b"\x00" not in buf:
            chunk = s.recv(65536)
            if not chunk:
                break
            buf += chunk
    finally:
        s.close()
    if not buf:
        raise RuntimeError("Blender closed the connection without responding")
    return json.loads(buf.split(b"\x00")[0].decode())


def render_response(resp):
    """Flatten the add-on response into MCP text content."""
    parts = []
    if resp.get("stdout"):
        parts.append(resp["stdout"].rstrip())
    if resp.get("stderr"):
        parts.append("STDERR:\n" + resp["stderr"].rstrip())
    if resp.get("status") == "error":
        parts.append("ERROR:\n" + str(resp.get("message", "")).rstrip())
        return "\n".join(parts) or "unknown error", True
    parts.append("RESULT:\n" + json.dumps(resp.get("result"), indent=2))
    return "\n".join(parts), False


def send(msg):
    sys.stdout.write(json.dumps(msg) + "\n")
    sys.stdout.flush()


def handle(req):
    method = req.get("method")
    rid = req.get("id")

    if method == "initialize":
        return {
            "jsonrpc": "2.0",
            "id": rid,
            "result": {
                "protocolVersion": PROTOCOL_VERSION,
                "capabilities": {"tools": {}},
                "serverInfo": {"name": "blender", "version": "1.0.0"},
            },
        }

    if method in ("notifications/initialized", "initialized"):
        return None  # notification: no reply

    if method == "tools/list":
        return {"jsonrpc": "2.0", "id": rid, "result": {"tools": TOOLS}}

    if method == "tools/call":
        params = req.get("params") or {}
        if params.get("name") != "blender_execute":
            return {
                "jsonrpc": "2.0",
                "id": rid,
                "error": {"code": -32601, "message": "Unknown tool: %s" % params.get("name")},
            }
        code = (params.get("arguments") or {}).get("code", "")
        try:
            resp = blender_execute(code)
            text, is_err = render_response(resp)
        except Exception as ex:  # surface connection issues as tool errors, not crashes
            text, is_err = "Failed to reach Blender at %s:%d — %s" % (HOST, PORT, ex), True
        return {
            "jsonrpc": "2.0",
            "id": rid,
            "result": {"content": [{"type": "text", "text": text}], "isError": is_err},
        }

    if rid is None:
        return None  # unknown notification
    return {"jsonrpc": "2.0", "id": rid, "error": {"code": -32601, "message": "Method not found: %s" % method}}


def main():
    for line in sys.stdin:
        line = line.strip()
        if not line:
            continue
        try:
            req = json.loads(line)
        except json.JSONDecodeError:
            continue
        try:
            resp = handle(req)
        except Exception as ex:
            resp = {
                "jsonrpc": "2.0",
                "id": req.get("id"),
                "error": {"code": -32603, "message": str(ex)},
            }
        if resp is not None:
            send(resp)


if __name__ == "__main__":
    main()
