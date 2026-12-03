using System.Security.Cryptography;

namespace PsVTBOutService.Services
{
    public sealed class CryptoService()
    {
        public static byte[] AesEncrypt(byte[] plain, byte[] key, byte[] iv)
        {
            var aes = Aes.Create();
            aes.KeySize = 256;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            aes.Key = key;
            aes.IV = iv;
            using var encryptor = aes.CreateEncryptor();
            return encryptor.TransformFinalBlock(plain, 0, plain.Length);
        }

        public static byte[] AesDecrypt(byte[] cipher, byte[] key, byte[] iv)
        {
            var aes = Aes.Create();
            aes.KeySize = 256;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            aes.Key = key;
            aes.IV = iv;
            using var decryptor = aes.CreateDecryptor();
            return decryptor.TransformFinalBlock(cipher, 0, cipher.Length);
        }

        public static string SignData(byte[] data, RSA rsaWithPrivateKey)
        {
            if (rsaWithPrivateKey is null) throw new ArgumentNullException(nameof(rsaWithPrivateKey));
            var sig = rsaWithPrivateKey.SignData(data, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            return Convert.ToBase64String(sig);
        }

        public static bool VerifySignature(byte[] data, string signatureBase64, RSA rsaWithPublicKey)
        {
            if (rsaWithPublicKey is null) throw new ArgumentNullException(nameof(rsaWithPublicKey));
            var sig = Convert.FromBase64String(signatureBase64 ?? string.Empty);
            return rsaWithPublicKey.VerifyData(data, sig, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        }

        public static string EncryptAesKeyWithRsa(byte[] aesKey, RSA recipientPublicRsa)
        {
            if (recipientPublicRsa is null) throw new ArgumentNullException(nameof(recipientPublicRsa));
            var enc = recipientPublicRsa.Encrypt(aesKey, RSAEncryptionPadding.Pkcs1);
            return Convert.ToBase64String(enc);
        }

        public static byte[] DecryptAesKeyWithRsa(string encryptedKeyBase64, RSA rsaWithPrivateKey)
        {
            if (rsaWithPrivateKey is null) throw new ArgumentNullException(nameof(rsaWithPrivateKey));
            var enc = Convert.FromBase64String(encryptedKeyBase64 ?? string.Empty);
            return rsaWithPrivateKey.Decrypt(enc, RSAEncryptionPadding.Pkcs1);

        }

        public static RSA LoadPublicKey(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                throw new InvalidOperationException("Public key path is not configured.");

            var rsa = RSA.Create();
            rsa.ImportFromPem(File.ReadAllText(path));

            return rsa;
        }

        public static RSA LoadPrivateKey(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                throw new InvalidOperationException("Private key path is not configured.");

            var privateKeyPem = File.ReadAllText(path);
            var rsa = RSA.Create();
            rsa.ImportFromPem(privateKeyPem);

            return rsa;
        }
    }
}
