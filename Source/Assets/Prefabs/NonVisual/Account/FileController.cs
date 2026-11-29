using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath
{
    public static class FileController
    {
#if UNITY_EDITOR
        [MenuItem("Assets/Craze Path/File Controller/Show in Explorer")]
        public static void ShowInExplorer()
        {
            EditorUtility.RevealInFinder(Application.persistentDataPath);
        }

        [MenuItem("Assets/Craze Path/File Controller/Remove All")]
        public static void RemoveAll()
        {
            DeleteDataStore();
        }

        [MenuItem("Assets/Craze Path/File Controller/Decipher")]
        public static void Decipher()
        {
            DataStore dataStore = ScriptableObject.CreateInstance<DataStore>();
            LoadDataStore(ref dataStore);
            using (FileStream fileStream = new FileStream(GetSaveFilename("DataStore_plain.sav"), FileMode.Create))
            {
                using (XmlWriter writer = XmlWriter.Create(fileStream))
                {
                    writer.WriteStartElement("DataStore");
                    dataStore.SerializeToXml(writer);
                    writer.WriteEndElement();
                    writer.Close();
                }
            }
        }
#endif



        public static string GetSaveFilename(string filename)
        {
            return string.Format("{0}/{1}", Application.persistentDataPath, filename);
        }

        public static byte[] GetUniqueDeviceBytes()
        {
            return Encoding.ASCII.GetBytes(SystemInfo.deviceUniqueIdentifier);
        }

        public static void DeleteDataStore()
        {
            if (File.Exists(GetSaveFilename("DataStore.sav")))
                File.Delete(GetSaveFilename("DataStore.sav"));

            if (File.Exists(GetSaveFilename("DataStore_plain.sav")))
                File.Delete(GetSaveFilename("DataStore_plain.sav"));
        }

        public static void CreateRijndael(byte[] password, out byte[] salt, out Rijndael rijndael)
        {
            var random = new RNGCryptoServiceProvider();
            salt = new byte[32];
            random.GetBytes(salt);
            var byteGenerator = new Rfc2898DeriveBytes(password, salt, 1000);

            var key = byteGenerator.GetBytes(32);
            var iv = new byte[16];
            random.GetBytes(iv);
            rijndael = Rijndael.Create();
            rijndael.Key = key;
            rijndael.IV = iv;
        }

        public static void SerializeRijndael(Stream stream, byte[] salt, Rijndael rijndael)
        {
            var random = new RNGCryptoServiceProvider();

            void WriteGarbage(int count)
            {
                var garbage = new byte[count];
                random.GetBytes(garbage);
                stream.Write(garbage, 0, garbage.Length);
            }



            WriteGarbage(26);
            stream.Write(salt, 0, salt.Length);

            WriteGarbage(10);
            stream.Write(rijndael.IV, 0, rijndael.IV.Length);

            WriteGarbage(7);
        }

        public static void DeserializeRijndael(byte[] password, Stream stream, out Rijndael rijndael)
        {
            void ReadGarbage(int count)
            {
                byte[] garbage = new byte[count];
                stream.Read(garbage, 0, garbage.Length);
            }



            ReadGarbage(26);
            var salt = new byte[32];
            stream.Read(salt, 0, salt.Length);

            ReadGarbage(10);
            var iv = new byte[16];
            stream.Read(iv, 0, iv.Length);

            ReadGarbage(7);

            var byteGenerator = new Rfc2898DeriveBytes(password, salt, 1000);
            var key = byteGenerator.GetBytes(32);
            rijndael = Rijndael.Create();
            rijndael.Key = key;
            rijndael.IV = iv;
        }

        public static bool IsSaveFromNewerVersion(XElement xElement)
        {
            DataStore dataStore = ScriptableObject.CreateInstance<DataStore>();
            dataStore.DeserializeFromXml(xElement);
            return float.Parse(  dataStore.version, CultureInfo.InvariantCulture.NumberFormat) >
                   float.Parse(Application.version, CultureInfo.InvariantCulture.NumberFormat);
        }

        public static void SaveDataStore(DataStore dataStore)
        {
            CreateRijndael(GetUniqueDeviceBytes(), out byte[] salt, out Rijndael rijndael);
            DeleteDataStore();
            using (FileStream fileStream = new FileStream(GetSaveFilename("DataStore.sav"), FileMode.Create))
            {
                SerializeRijndael(fileStream, salt, rijndael);
                using (CryptoStream cryptoStream = new CryptoStream(fileStream, rijndael.CreateEncryptor(), CryptoStreamMode.Write))
                {
                    using (XmlWriter writer = XmlWriter.Create(cryptoStream))
                    {
                        writer.WriteStartElement("DataStore");
                        dataStore.SerializeToXml(writer);
                        writer.WriteEndElement();
                        writer.Close();
                    }
                }
            }
        }

        public static bool LoadDataStore(ref DataStore dataStore)
        {
            bool localGood = true;
            DataStore local = ScriptableObject.CreateInstance<DataStore>();
            local.Default();
            try
            {
                if (File.Exists(GetSaveFilename("DataStore.sav")))
                {
                    using (FileStream fileStream = new FileStream(GetSaveFilename("DataStore.sav"), FileMode.Open))
                    {
                        DeserializeRijndael(GetUniqueDeviceBytes(), fileStream, out Rijndael rijndael);
                        using (CryptoStream cryptoStream = new CryptoStream(fileStream, rijndael.CreateDecryptor(), CryptoStreamMode.Read))
                        {
                            XElement xElement = XDocument.Load(cryptoStream).Root;
                            if (IsSaveFromNewerVersion(xElement))
                                throw new Exception("Cannot load save created in newer version of application. Please update");
                            local.DeserializeFromXml(xElement);
                        }
                    }
                }
            }
            catch
            {
                localGood = false;
                local = ScriptableObject.CreateInstance<DataStore>();
                local.Default();
            }
            if (!local.Validate())
                localGood = false;

            dataStore = local;
            dataStore.version = Application.version;
            dataStore.progressLogs.RemoveAll(element => element.sessionOnly);
            return localGood;
        }

        public static IEnumerator SaveDataStoreAsync(DataStore dataStore, Action onResult)
        {
            SaveDataStore(dataStore);
            onResult?.Invoke();
            yield break;
        }

        public static IEnumerator LoadDataStoreAsync(Action<bool, DataStore> onResult)
        {
            DataStore local = null;
            bool localGood = LoadDataStore(ref local);
            onResult.Invoke(localGood, local);
            yield break;
        }
    }
}