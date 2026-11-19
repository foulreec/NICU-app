using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace JourneyHome.Data
{
    // Fictional-data prototype only. Cloud sessions never write through this repository.
    public sealed class LocalCareRepository
    {
        private readonly string path;
        public LocalCareRepository(string filePath) { path = filePath; }

        public CareDatabase Load()
        {
            if (!File.Exists(path)) return new CareDatabase();
            try
            {
                var database = JsonUtility.FromJson<CareDatabase>(File.ReadAllText(path));
                Validate(database);
                return database;
            }
            catch (Exception error) when (error is ArgumentException || error is FormatException ||
                error is InvalidDataException || error is NullReferenceException)
            {
                // Never replace an unreadable save with an empty database.
                throw new InvalidDataException("The local demo save could not be read. Its original file has been preserved.");
            }
        }

        public void Save(CareDatabase database)
        {
            Validate(database);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, JsonUtility.ToJson(database, true));
            if (File.Exists(path)) File.Replace(temporary, path, path + ".bak");
            else File.Move(temporary, path);
        }

        public static void Validate(CareDatabase database)
        {
            if (database == null || database.version != 1 || database.infants == null)
                throw new InvalidDataException("Unsupported care database format.");
            if (database.infants.Select(record => record.profile.id).Distinct().Count() != database.infants.Count)
                throw new InvalidDataException("Duplicate baby IDs.");
            foreach (var infant in database.infants)
            {
                CareStates.ValidateProfile(infant.profile.nickname, infant.profile.developmentalWeek);
                if (string.IsNullOrEmpty(infant.profile.id) || infant.updates == null)
                    throw new InvalidDataException("Incomplete infant record.");
                if (infant.updates.Select(update => update.id).Distinct().Count() != infant.updates.Count)
                    throw new InvalidDataException("Duplicate update IDs.");
                foreach (var update in infant.updates)
                {
                    if (string.IsNullOrEmpty(update.id) || update.infantId != infant.profile.id ||
                        !CareStates.IsValid(update.track, update.state) || update.source != "parent_reported" ||
                        string.IsNullOrEmpty(update.recordedBy) || !DateTimeOffset.TryParse(update.effectiveAtUtc, out _) ||
                        !DateTimeOffset.TryParse(update.recordedAtUtc, out _))
                        throw new InvalidDataException("Invalid progress update.");
                }
            }
            if (database.selectedInfantId != null && database.Selected == null)
                throw new InvalidDataException("Selected baby is missing.");
        }
    }
}
