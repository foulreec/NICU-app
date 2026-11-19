using System;
using UnityEngine;

namespace JourneyHome.Data
{
    // Device-local prototype data. No clinical milestones or discharge decisions are stored.
    [Serializable]
    public sealed class JourneyProgress
    {
        public int version = 1;
        public int developmentalWeek;
        public int completedWorlds;
        public int currentWorld;
        public string weather = "A quiet start";
        public string reflection = "";
        public int boardPosition;
        public int boardTurns;
        public bool boardInterlude;
        public int boardPuzzle;
        public string[] boardCards = Array.Empty<string>();

        public bool HasWeek => developmentalWeek >= 23 && developmentalWeek <= 52;
        public bool IsComplete(int world) => world >= 0 && world < JourneyWorld.All.Length &&
            (completedWorlds & (1 << world)) != 0;
        public bool IsUnlocked(int world) => world >= 0 && world < JourneyWorld.All.Length &&
            (world == 0 || IsComplete(world - 1));
        public int Stars
        {
            get
            {
                int count = 0;
                for (int i = 0; i < JourneyWorld.All.Length; i++) if (IsComplete(i)) count++;
                return count;
            }
        }

        public bool Complete(int world)
        {
            if (!IsUnlocked(world) || IsComplete(world)) return false;
            completedWorlds |= 1 << world;
            return true;
        }

        public static JourneyProgress Load(string key)
        {
            try
            {
                var result = JsonUtility.FromJson<JourneyProgress>(PlayerPrefs.GetString(key, ""));
                if (result == null || result.version != 1) return new JourneyProgress();
                if (!result.HasWeek) result.developmentalWeek = 0;
                // Only a contiguous completed route is valid; repair stale or malformed data.
                int contiguous = 0;
                for (int i = 0; i < JourneyWorld.All.Length && result.IsComplete(i); i++) contiguous |= 1 << i;
                result.completedWorlds = contiguous;
                result.currentWorld = Mathf.Clamp(result.currentWorld, 0, JourneyWorld.All.Length - 1);
                if (!result.IsUnlocked(result.currentWorld)) result.currentWorld = result.Stars;
                if (result.weather != "Sunny moments" && result.weather != "Foggy feelings" && result.weather != "A resting day")
                    result.weather = "A quiet start";
                result.reflection = (result.reflection ?? "");
                if (result.reflection.Length > 600) result.reflection = result.reflection.Substring(0, 600);
                result.boardPosition = Mathf.Clamp(result.boardPosition, 0, JourneyBoardRules.LastSpace);
                result.boardTurns = Mathf.Clamp(result.boardTurns, 0, 1000000);
                result.boardPuzzle = Mathf.Clamp(result.boardPuzzle, 0, 1);
                result.boardCards = result.boardCards ?? Array.Empty<string>();
                if (result.boardCards.Length > 64) result.boardCards = Array.Empty<string>();
                return result;
            }
            catch (ArgumentException) { return new JourneyProgress(); }
        }

        public void Save(string key)
        {
            PlayerPrefs.SetString(key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }
    }
}
