using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using WindowResizer.Application.Ports;

namespace WindowResizer.Platform.Updates
{
    internal sealed class Sha256FileHasher : IFileHasher
    {
        public string ComputeSha256Hex(string filePath)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream fs = File.OpenRead(filePath))
            {
                byte[] hash = sha.ComputeHash(fs);
                StringBuilder sb = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash)
                    sb.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return sb.ToString().ToLowerInvariant();
            }
        }
    }
}
