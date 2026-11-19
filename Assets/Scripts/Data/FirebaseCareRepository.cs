using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine.Networking;

namespace JourneyHome.Data
{
    // Uses Firebase's documented HTTPS APIs, so no native SDK import is needed.
    // Tokens live only in memory. Firestore Security Rules enforce every request.
    public sealed class FirebaseCareRepository : IDisposable
    {
        private readonly string apiKey;
        private readonly string documents;
        private readonly string documentName;
        private readonly CancellationTokenSource lifetime = new CancellationTokenSource();
        private string idToken;
        private string refreshToken;
        private DateTimeOffset expiresAt;
        public string UserId { get; private set; }

        public FirebaseCareRepository(FirebaseConnectionSettings settings)
        {
            if (settings == null || !settings.IsConfigured)
                throw new InvalidOperationException("Firebase has not been connected yet.");
            apiKey = Uri.EscapeDataString(settings.webApiKey.Trim());
            documentName = "projects/" + settings.projectId.Trim() + "/databases/(default)/documents";
            documents = "https://firestore.googleapis.com/v1/" + documentName;
        }

        public async Task Authenticate(string email, string password, bool createAccount)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
                throw new ArgumentException("Enter your email and password.");
            var response = await Request("https://identitytoolkit.googleapis.com/v1/accounts:" +
                (createAccount ? "signUp" : "signInWithPassword") + "?key=" + apiKey, "POST",
                new JObject { ["email"] = email.Trim(), ["password"] = password, ["returnSecureToken"] = true });
            SetTokens(response, false);
        }

        public async Task<CareDatabase> Load()
        {
            await EnsureToken();
            var result = await Request(documents + ":runQuery", "POST", new JObject
            {
                ["structuredQuery"] = new JObject
                {
                    ["from"] = new JArray(new JObject { ["collectionId"] = "babies" }),
                    ["where"] = new JObject { ["fieldFilter"] = new JObject
                    {
                        ["field"] = new JObject { ["fieldPath"] = "caregiverIds" },
                        ["op"] = "ARRAY_CONTAINS", ["value"] = Value(UserId)
                    } }
                }
            }, true);
            var database = new CareDatabase();
            foreach (var row in (JArray)result)
            {
                if (row["document"] == null) continue;
                var record = new InfantRecord { profile = ReadProfile(row["document"]) };
                foreach (var document in await ListDocuments("babies/" + record.profile.id + "/progress"))
                    record.updates.Add(ReadUpdate(document, record.profile.id));
                database.infants.Add(record);
            }
            database.selectedInfantId = database.infants.FirstOrDefault()?.profile.id;
            LocalCareRepository.Validate(database);
            return database;
        }

        public async Task<List<NicuContent>> LoadContent()
        {
            await EnsureToken();
            var result = await Request(documents + ":runQuery", "POST", new JObject
            {
                ["structuredQuery"] = new JObject
                {
                    ["from"] = new JArray(new JObject { ["collectionId"] = "nicuContent" }),
                    ["where"] = new JObject { ["fieldFilter"] = new JObject
                    {
                        ["field"] = new JObject { ["fieldPath"] = "published" },
                        ["op"] = "EQUAL", ["value"] = new JObject { ["booleanValue"] = true }
                    } }
                }
            }, true);
            var items = new List<NicuContent>();
            foreach (var row in (JArray)result)
            {
                var document = row["document"];
                if (document == null) continue;
                var fields = document["fields"];
                items.Add(new NicuContent
                {
                    id = Id(document), title = ReadString(fields, "title"), body = ReadString(fields, "body"),
                    sourceNote = ReadString(fields, "sourceNote"), minimumWeeks = ReadInt(fields, "minimumWeeks"),
                    maximumWeeks = ReadInt(fields, "maximumWeeks"), version = ReadInt(fields, "version"),
                    breathingStates = ReadArray(fields, "breathingStates"), feedingStates = ReadArray(fields, "feedingStates"),
                    published = fields["published"]?["booleanValue"]?.Value<bool>() == true,
                    journeySteps = ReadInt(fields, "journeySteps"), journeyNote = ReadString(fields, "journeyNote")
                });
            }
            return items;
        }

        public async Task CreateInfant(InfantProfile profile)
        {
            CareStates.ValidateProfile(profile.nickname, profile.developmentalWeek);
            await EnsureToken();
            await Request(documents + "/babies?documentId=" + Uri.EscapeDataString(profile.id), "POST", new JObject
            {
                ["fields"] = new JObject
                {
                    ["nickname"] = Value(profile.nickname), ["developmentalWeek"] = Value(profile.developmentalWeek),
                    ["ownerId"] = Value(UserId), ["caregiverIds"] = new JObject
                    { ["arrayValue"] = new JObject { ["values"] = new JArray(Value(UserId)) } }
                }
            }, true);
        }

        public async Task UpdateProfile(InfantProfile profile)
        {
            CareStates.ValidateProfile(profile.nickname, profile.developmentalWeek);
            await EnsureToken();
            await Request(documents + "/babies/" + Uri.EscapeDataString(profile.id) +
                "?updateMask.fieldPaths=nickname&updateMask.fieldPaths=developmentalWeek&currentDocument.exists=true", "PATCH",
                new JObject { ["fields"] = new JObject
                { ["nickname"] = Value(profile.nickname), ["developmentalWeek"] = Value(profile.developmentalWeek) } }, true);
        }

        public async Task<CareUpdate> AddUpdate(CareUpdate update)
        {
            if (!CareStates.IsValid(update.track, update.state)) throw new ArgumentException("Choose a valid status.");
            await EnsureToken();
            string path = "babies/" + Uri.EscapeDataString(update.infantId) + "/progress/" + Uri.EscapeDataString(update.id);
            var fields = new JObject
            {
                ["track"] = Value(update.track), ["state"] = Value(update.state),
                ["effectiveAt"] = new JObject { ["timestampValue"] = update.effectiveAtUtc },
                ["recordedBy"] = Value(UserId), ["source"] = Value("parent_reported")
            };
            try
            {
                await Request(documents + ":commit", "POST", new JObject { ["writes"] = new JArray(new JObject
                {
                    ["update"] = new JObject { ["name"] = documentName + "/" + path, ["fields"] = fields },
                    ["currentDocument"] = new JObject { ["exists"] = false },
                    ["updateTransforms"] = new JArray(new JObject
                    { ["fieldPath"] = "recordedAt", ["setToServerValue"] = "REQUEST_TIME" })
                }) }, true);
            }
            catch (FirebaseRequestException error) when (error.StatusCode == 409)
            {
                // A retry after a lost response must not append a duplicate observation.
                var previous = ReadUpdate(await Request(documents + "/" + path, "GET", null, true), update.infantId);
                if (previous.state != update.state || previous.track != update.track || previous.recordedBy != UserId ||
                    DateTimeOffset.Parse(previous.effectiveAtUtc) != DateTimeOffset.Parse(update.effectiveAtUtc)) throw;
                return previous;
            }
            return ReadUpdate(await Request(documents + "/" + path, "GET", null, true), update.infantId);
        }

        private async Task<List<JToken>> ListDocuments(string collection)
        {
            var result = new List<JToken>();
            string page = "";
            do
            {
                await EnsureToken();
                var response = await Request(documents + "/" + collection + "?pageSize=100&pageToken=" +
                    Uri.EscapeDataString(page), "GET", null, true);
                if (response["documents"] is JArray batch) result.AddRange(batch);
                page = response["nextPageToken"]?.Value<string>() ?? "";
            } while (page.Length != 0);
            return result;
        }

        private async Task EnsureToken()
        {
            if (string.IsNullOrEmpty(idToken)) throw new InvalidOperationException("Sign in to access your baby's records.");
            if (DateTimeOffset.UtcNow < expiresAt.AddMinutes(-2)) return;
            var response = await Request("https://securetoken.googleapis.com/v1/token?key=" + apiKey, "POST", null,
                false, "grant_type=refresh_token&refresh_token=" + Uri.EscapeDataString(refreshToken));
            SetTokens(response, true);
        }

        private void SetTokens(JToken response, bool refresh)
        {
            idToken = response[refresh ? "id_token" : "idToken"].Value<string>();
            refreshToken = response[refresh ? "refresh_token" : "refreshToken"].Value<string>();
            UserId = response[refresh ? "user_id" : "localId"].Value<string>();
            expiresAt = DateTimeOffset.UtcNow.AddSeconds(double.Parse(
                response[refresh ? "expires_in" : "expiresIn"].Value<string>(), CultureInfo.InvariantCulture));
        }

        private async Task<JToken> Request(string url, string method, JToken body, bool authorized = false, string form = null)
        {
            lifetime.Token.ThrowIfCancellationRequested();
            using (var request = new UnityWebRequest(url, method))
            {
                request.downloadHandler = new DownloadHandlerBuffer();
                request.timeout = 25;
                if (body != null || form != null)
                {
                    request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(form ?? body.ToString(Newtonsoft.Json.Formatting.None)));
                    request.SetRequestHeader("Content-Type", form == null ? "application/json" : "application/x-www-form-urlencoded");
                }
                if (authorized) request.SetRequestHeader("Authorization", "Bearer " + idToken);
                var operation = request.SendWebRequest();
                while (!operation.isDone)
                {
                    if (lifetime.IsCancellationRequested) { request.Abort(); lifetime.Token.ThrowIfCancellationRequested(); }
                    await Task.Yield();
                }
                lifetime.Token.ThrowIfCancellationRequested();
                if (request.result != UnityWebRequest.Result.Success)
                    throw new FirebaseRequestException(request.responseCode);
                return string.IsNullOrWhiteSpace(request.downloadHandler.text) ? new JObject() : JToken.Parse(request.downloadHandler.text);
            }
        }

        private static JObject Value(string value) => new JObject { ["stringValue"] = value };
        private static JObject Value(int value) => new JObject { ["integerValue"] = value.ToString(CultureInfo.InvariantCulture) };
        private static string Id(JToken document) => document["name"].Value<string>().Split('/').Last();
        private static string ReadString(JToken fields, string key) => fields[key]?["stringValue"]?.Value<string>() ?? "";
        private static int ReadInt(JToken fields, string key) => int.TryParse(fields[key]?["integerValue"]?.Value<string>(), out int value) ? value : 0;
        private static string[] ReadArray(JToken fields, string key) =>
            (fields[key]?["arrayValue"]?["values"] as JArray)?.Select(value => value["stringValue"].Value<string>()).ToArray() ?? Array.Empty<string>();
        private static InfantProfile ReadProfile(JToken document)
        {
            var fields = document["fields"];
            return new InfantProfile { id = Id(document), ownerId = ReadString(fields, "ownerId"),
                nickname = ReadString(fields, "nickname"), developmentalWeek = ReadInt(fields, "developmentalWeek"),
                caregiverIds = ReadArray(fields, "caregiverIds") };
        }
        private static CareUpdate ReadUpdate(JToken document, string infantId)
        {
            var fields = document["fields"];
            return new CareUpdate { id = Id(document), infantId = infantId,
                track = ReadString(fields, "track"), state = ReadString(fields, "state"),
                source = ReadString(fields, "source"), recordedBy = ReadString(fields, "recordedBy"),
                effectiveAtUtc = fields["effectiveAt"]["timestampValue"].Value<string>(),
                recordedAtUtc = fields["recordedAt"]["timestampValue"].Value<string>() };
        }

        public void Dispose()
        {
            lifetime.Cancel();
            idToken = null; refreshToken = null; UserId = null;
        }
    }

    public sealed class FirebaseRequestException : Exception
    {
        public long StatusCode { get; }
        public FirebaseRequestException(long status) : base(status == 401 ? "Your sign-in has expired. Sign out and sign in again." :
            status == 403 ? "Access was denied. Check your account and the deployed Firebase rules." :
            status == 400 ? "The request was rejected. Check your sign-in details and Firebase setup." :
            status == 409 ? "This record already exists. Reload your records before trying again." :
            "Could not reach Firebase. Check your connection and try again.") { StatusCode = status; }
    }
}
