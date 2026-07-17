using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace PipeFlow.Save
{
    /// <summary>
    /// The local-file source of truth. File format is one integrity-hash line followed by
    /// the JSON payload. Writes are atomic (temp file → File.Replace, with the old file
    /// becoming a .bak); reads auto-recover from the .bak when the primary is missing,
    /// corrupt, or fails its integrity check. Directory is injected so tests can isolate.
    /// </summary>
    public class LocalFileSaveStore : ISaveStore
    {
        private readonly string path;
        private readonly string bak;
        private readonly string tmp;

        public LocalFileSaveStore(string directory, string fileName = "rootbound_save.json")
        {
            path = Path.Combine(directory, fileName);
            bak = path + ".bak";
            tmp = path + ".tmp";
        }

        public SaveData Load()
        {
            SaveData data = TryRead(path) ?? TryRead(bak) ?? new SaveData();
            SaveMigrations.Migrate(data);
            return data;
        }

        private SaveData TryRead(string file)
        {
            try
            {
                if (!File.Exists(file)) return null;

                string content = File.ReadAllText(file);
                int nl = content.IndexOf('\n');
                if (nl <= 0) return null;

                string hash = content.Substring(0, nl);
                string json = content.Substring(nl + 1);
                if (!SaveIntegrity.Verify(json, hash))
                {
                    Debug.LogWarning($"[SaveStore] Integrity check failed for {Path.GetFileName(file)}; treating as corrupt.");
                    return null;
                }

                return JsonUtility.FromJson<SaveData>(json);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveStore] Read failed for {Path.GetFileName(file)}: {e.Message}");
                return null;
            }
        }

        public void Persist(SaveData data)
        {
            if (data == null) return;

            try
            {
                string json = JsonUtility.ToJson(data);
                string hash = SaveIntegrity.Compute(json);
                string content = hash + "\n" + json;

                File.WriteAllText(tmp, content, new UTF8Encoding(false));

                if (File.Exists(path))
                {
                    try
                    {
                        // Atomic swap; the previous good file becomes the .bak in one call.
                        File.Replace(tmp, path, bak);
                    }
                    catch (Exception)
                    {
                        // Some Android filesystems reject File.Replace — do it by hand.
                        if (File.Exists(bak)) File.Delete(bak);
                        File.Copy(path, bak, true);
                        File.Delete(path);
                        File.Move(tmp, path);
                    }
                }
                else
                {
                    File.Move(tmp, path);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveStore] Persist failed: {e.Message}");
            }
        }
    }
}
