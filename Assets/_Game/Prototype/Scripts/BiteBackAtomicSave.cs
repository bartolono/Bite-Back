using System.IO;
using System.Text;

namespace BiteBack.Prototype
{
    // One snapshot contains both the wallet and processed purchase tokens. An interrupted
    // write leaves the previous complete snapshot in place. Never confirm on a write failure.
    public static class BiteBackAtomicSave
    {
        public static void Write(string path, string json)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temporary = path + ".tmp";
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
        }
    }
}
