using System;
using System.IO;
using System.Text;

namespace Sheeko.Core
{
    public enum LoadResult { Fresh, Loaded, FromBackup, Damaged }

    /// <summary>
    /// Keeps the save on this device. A new save is written beside the old one and then swapped in, so a crash or
    /// a flat battery half way through leaves at least one good copy.
    /// </summary>
    public sealed class SaveStore
    {
        readonly string _folder, _main, _new, _backup;
        readonly object _disk = new object();
        int _asked, _written;

        public SaveStore(string folder)
        {
            _folder = folder;
            _main = Path.Combine(folder, "save.json");
            _new = Path.Combine(folder, "save.new");
            _backup = Path.Combine(folder, "save.bak");
        }

        /// <summary>Why the last load or save failed, for the log. Null when it worked.</summary>
        public string LastProblem { get; private set; }

        public SaveData Load(out LoadResult result)
        {
            LastProblem = null;
            var anyFile = false;
            // save.new is only complete if it reads back, and then it is the newest copy
            foreach (var path in new[] { _new, _main, _backup })
            {
                try
                {
                    if (!File.Exists(path)) continue;
                    anyFile = true;
                    var data = SaveFormat.Read(File.ReadAllText(path, Encoding.UTF8));
                    result = path == _backup ? LoadResult.FromBackup : LoadResult.Loaded;
                    return data;
                }
                catch (Exception e) when (e is DataException || e is IOException || e is UnauthorizedAccessException)
                {
                    LastProblem = Path.GetFileName(path) + ": " + e.Message;
                    SetAside(path);
                }
            }
            result = anyFile ? LoadResult.Damaged : LoadResult.Fresh;
            return new SaveData();
        }

        /// <summary>Returns false when the save could not be written. The game carries on and tries again later.</summary>
        public bool Save(SaveData data) => Prepare(data)();

        /// <summary>
        /// Takes a copy of the data now and returns the slow part, which waits for the disk. That part may run on another thread, and it
        /// returns the same as Save. It does nothing when something newer was written in the meantime.
        /// </summary>
        public Func<bool> Prepare(SaveData data)
        {
            var number = ++_asked;
            byte[] bytes;
            try { bytes = new UTF8Encoding(false).GetBytes(SaveFormat.Write(data)); }
            catch (DataException e)
            {
                LastProblem = e.Message;
                return () => false;
            }
            return () => { lock (_disk) return number < _written || Write(number, bytes); };
        }

        bool Write(int number, byte[] bytes)
        {
            try
            {
                Directory.CreateDirectory(_folder);
                using (var f = new FileStream(_new, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    f.Write(bytes, 0, bytes.Length);
                    f.Flush(true);
                }
                if (File.Exists(_main))
                {
                    File.Delete(_backup);
                    File.Move(_main, _backup);
                }
                File.Move(_new, _main);
                _written = number;
                LastProblem = null;
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                LastProblem = e.Message;
                return false;
            }
        }

        /// <summary>
        /// Saves, and then removes every older copy. Used when a grown-up deletes a child, so nothing about that child stays behind.
        /// </summary>
        public bool SaveAndForgetOldCopies(SaveData data)
        {
            if (!Save(data)) return false;
            try
            {
                foreach (var path in new[] { _backup, _main + ".damaged", _new + ".damaged", _backup + ".damaged" }) File.Delete(path);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                LastProblem = e.Message;
                return false;
            }
        }

        // An unreadable save is moved aside. It might still be rescued, and the next save must not turn it into the backup.
        static void SetAside(string path)
        {
            try
            {
                File.Delete(path + ".damaged");
                File.Move(path, path + ".damaged");
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { /* nothing more can be done */ }
        }
    }
}
