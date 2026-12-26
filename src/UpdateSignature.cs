using System;
using System.Security.Cryptography;
using System.Text;

namespace RobloxMultiHub
{
    // RSA-3072 / SHA-256 signature over "which version this is" plus "what the exe's hash is". Signing the version
    // too means an old, validly signed exe cannot be passed off as a newer release.
    public static class UpdateSignature
    {
        public static string Payload(string version, string sha256)
        {
            return "RobloxMultiHub|" + version + "|" + (sha256 ?? "").ToLowerInvariant();
        }

        static RSACryptoServiceProvider Open(string xml)
        {
            RSACryptoServiceProvider rsa = new RSACryptoServiceProvider(new CspParameters(24));   // 24 = RSA with SHA-2
            rsa.PersistKeyInCsp = false;
            rsa.FromXmlString(xml);
            return rsa;
        }

        public static void NewKey(out string privateXml, out string publicXml)
        {
            using (RSACryptoServiceProvider rsa = new RSACryptoServiceProvider(3072, new CspParameters(24)))
            {
                rsa.PersistKeyInCsp = false;
                privateXml = rsa.ToXmlString(true);
                publicXml = rsa.ToXmlString(false);
            }
        }

        public static string Sign(string privateXml, string version, string sha256)
        {
            using (RSACryptoServiceProvider rsa = Open(privateXml))
                return Convert.ToBase64String(rsa.SignData(Encoding.UTF8.GetBytes(Payload(version, sha256)), CryptoConfig.MapNameToOID("SHA256")));
        }

        public static bool Verify(string publicXml, string version, string sha256, string signature)
        {
            try
            {
                using (RSACryptoServiceProvider rsa = Open(publicXml))
                    return rsa.VerifyData(Encoding.UTF8.GetBytes(Payload(version, sha256)), CryptoConfig.MapNameToOID("SHA256"),
                        Convert.FromBase64String((signature ?? "").Trim()));
            }
            catch (FormatException) { return false; }
            catch (CryptographicException) { return false; }
        }
    }
}
