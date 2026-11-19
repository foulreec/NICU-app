using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using JourneyHome.Data;
using UnityEngine;

namespace JourneyHome.Managers
{
    public sealed class InfantCareSession : MonoBehaviour
    {
        public CareDatabase Database { get; private set; } = new CareDatabase();
        public IReadOnlyList<NicuContent> Content => content;
        public bool IsCloud => cloud != null;
        public bool Busy { get; private set; }
        public bool CanWrite => !localReadFailed || IsCloud;
        public string Message { get; private set; } = "Demo mode. Use fictional baby data only.";
        public FirebaseConnectionSettings Settings { get; private set; }
        public event Action Changed;
        private List<NicuContent> content = new List<NicuContent>();
        private LocalCareRepository local;
        private FirebaseCareRepository cloud;
        private FirebaseCareRepository signingIn;
        private bool localReadFailed;
        private CareUpdate pendingUpdate;

        private void Awake()
        {
            Settings = Resources.Load<FirebaseConnectionSettings>("FirebaseConnectionSettings");
            Initialize(Path.Combine(Application.persistentDataPath, "JourneyHome.CareDemo.v1.json"));
        }

        public void Initialize(string demoFile)
        {
            cloud?.Dispose(); cloud = null; signingIn?.Dispose(); signingIn = null; pendingUpdate = null;
            local = new LocalCareRepository(demoFile);
            LoadDemo();
        }

        private void LoadDemo()
        {
            localReadFailed = false;
            Database = new CareDatabase();
            try { Database = local.Load(); Message = "Demo mode. Use fictional baby data only."; }
            catch (Exception error) when (error is IOException || error is InvalidDataException || error is UnauthorizedAccessException)
            { localReadFailed = true; Message = "The demo save could not be opened. The original file is preserved; saving is disabled."; }
            var journey = GetComponent<JourneySession>();
            content = NicuContentCatalog.CreateDrafts(new[] { 23, 28, 30, 32, 34, 36 }
                .Select(week => journey == null ? null : journey.FindStage(week)));
        }

        public Task<bool> SignIn(string email, string password, bool createAccount) => Run(async () =>
        {
            var connection = new FirebaseCareRepository(Settings);
            signingIn = connection;
            try
            {
                await connection.Authenticate(email, password, createAccount);
                var database = await connection.Load();
                var library = await connection.LoadContent();
                cloud?.Dispose(); cloud = connection; signingIn = null;
                Database = database; content = library; pendingUpdate = null;
                Message = "Connected. Your records are saved online; internet access is required.";
            }
            catch { connection.Dispose(); signingIn = null; throw; }
        });

        public void SignOut()
        {
            if (Busy) return;
            cloud?.Dispose(); cloud = null; pendingUpdate = null;
            LoadDemo(); Changed?.Invoke();
        }

        public Task<bool> Refresh() => Run(async () =>
        {
            if (!IsCloud) { LoadDemo(); return; }
            var database = await cloud.Load();
            var library = await cloud.LoadContent();
            if (database.infants.Any(infant => infant.profile.id == Database.selectedInfantId))
                database.selectedInfantId = Database.selectedInfantId;
            Database = database; content = library;
            Message = "Your online records are up to date.";
        });

        public Task<bool> AddInfant(string nickname, int week) => Run(async () =>
        {
            EnsureWritable(); CareStates.ValidateProfile(nickname, week);
            var next = Clone();
            string owner = IsCloud ? cloud.UserId : "local-demo";
            var infant = new InfantRecord { profile = new InfantProfile
            {
                id = Guid.NewGuid().ToString("N"), nickname = nickname.Trim(), developmentalWeek = week,
                ownerId = owner, caregiverIds = new[] { owner }
            } };
            if (IsCloud) await cloud.CreateInfant(infant.profile);
            next.infants.Add(infant); next.selectedInfantId = infant.profile.id;
            Commit(next); Message = SavedMessage("Baby profile saved");
        });

        public Task<bool> SelectInfant(string id) => Run(() =>
        {
            EnsureWritable();
            var next = Clone();
            if (!next.infants.Any(infant => infant.profile.id == id)) throw new ArgumentException("Choose an existing baby.");
            next.selectedInfantId = id; Commit(next); pendingUpdate = null;
            Message = IsCloud ? "Baby selected." : "Demo baby selected.";
            return Task.CompletedTask;
        });

        public Task<bool> SaveProfile(string nickname, int week) => Run(async () =>
        {
            EnsureWritable(); CareStates.ValidateProfile(nickname, week);
            var next = Clone(); RequireSelected(next);
            next.Selected.profile.nickname = nickname.Trim(); next.Selected.profile.developmentalWeek = week;
            if (IsCloud) await cloud.UpdateProfile(next.Selected.profile);
            Commit(next); Message = SavedMessage("Baby profile updated");
        });

        public Task<bool> Record(string track, string state) => Run(async () =>
        {
            EnsureWritable();
            if (!CareStates.IsValid(track, state)) throw new ArgumentException("Choose a valid feeding or breathing status.");
            var next = Clone(); RequireSelected(next);
            string now = DateTimeOffset.UtcNow.ToString("O");
            if (pendingUpdate == null || pendingUpdate.infantId != next.selectedInfantId ||
                pendingUpdate.track != track || pendingUpdate.state != state)
                pendingUpdate = new CareUpdate { id = Guid.NewGuid().ToString("N"), infantId = next.selectedInfantId,
                    track = track, state = state, effectiveAtUtc = now, recordedAtUtc = now,
                    recordedBy = IsCloud ? cloud.UserId : "local-demo" };
            var update = IsCloud ? await cloud.AddUpdate(pendingUpdate) : pendingUpdate;
            if (!next.Selected.updates.Any(existing => existing.id == update.id)) next.Selected.updates.Add(update);
            Commit(next); pendingUpdate = null;
            Message = SavedMessage("Parent-reported " + track + " update saved");
        });

        private async Task<bool> Run(Func<Task> action)
        {
            if (Busy) return false;
            Busy = true; Message = "Working..."; Changed?.Invoke();
            try { await action(); return true; }
            catch (Exception error)
            {
                Message = error is ArgumentException || error is FirebaseRequestException || error is InvalidOperationException ?
                    error.Message : "The change could not be completed. Reload your records before trying again.";
                return false;
            }
            finally { Busy = false; if (this != null) Changed?.Invoke(); }
        }

        private CareDatabase Clone() => JsonUtility.FromJson<CareDatabase>(JsonUtility.ToJson(Database));
        private void Commit(CareDatabase next)
        {
            LocalCareRepository.Validate(next);
            if (!IsCloud) local.Save(next);
            Database = next;
        }
        private void EnsureWritable()
        { if (!CanWrite) throw new InvalidOperationException("Saving is disabled because the demo save could not be read."); }
        private static void RequireSelected(CareDatabase database)
        { if (database.Selected == null) throw new InvalidOperationException("Add or select a baby first."); }
        private string SavedMessage(string text) => text + (IsCloud ? " online." : " on this device (demo).");
        private void OnDestroy() { cloud?.Dispose(); cloud = null; signingIn?.Dispose(); signingIn = null; }
    }
}
