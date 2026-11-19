using System;
using System.Collections.Generic;
using System.Linq;

namespace JourneyHome.Data
{
    // Codes identify independent observations, not a ranked clinical pathway.
    public static class CareStates
    {
        public static readonly string[] Breathing = { "unknown", "ventilator", "cpap", "high_flow", "low_flow", "room_air", "other" };
        public static readonly string[] Feeding = { "unknown", "iv_nutrition", "tube", "tube_and_oral", "oral", "other" };

        public static string Label(string code)
        {
            switch (code)
            {
                case "unknown": return "Not entered / unsure";
                case "ventilator": return "Ventilator support";
                case "cpap": return "CPAP support";
                case "high_flow": return "High-flow support";
                case "low_flow": return "Low-flow support";
                case "room_air": return "Room air";
                case "iv_nutrition": return "IV nutrition";
                case "tube": return "Tube feeding";
                case "tube_and_oral": return "Tube and oral feeding";
                case "oral": return "Oral feeding";
                default: return "Other / individualized plan";
            }
        }

        public static bool IsValid(string track, string state) =>
            (track == "breathing" ? Breathing : track == "feeding" ? Feeding : Array.Empty<string>()).Contains(state);

        public static void ValidateProfile(string nickname, int week)
        {
            if (string.IsNullOrWhiteSpace(nickname) || nickname.Trim().Length > 40)
                throw new ArgumentException("Enter a nickname of 1 to 40 characters.");
            if (week != 0 && (week < 23 || week > 52))
                throw new ArgumentException("Enter a developmental week from 23 to 52, or leave it blank.");
        }
    }

    [Serializable]
    public sealed class InfantProfile
    {
        public string id;
        public string ownerId;
        public string[] caregiverIds = Array.Empty<string>();
        public string nickname;
        public int developmentalWeek;
    }

    [Serializable]
    public sealed class CareUpdate
    {
        public string id;
        public string infantId;
        public string track;
        public string state;
        public string effectiveAtUtc;
        public string recordedAtUtc;
        public string recordedBy;
        public string source = "parent_reported";
    }

    [Serializable]
    public sealed class NicuContent
    {
        public string id;
        public string title;
        public string body;
        public string sourceNote;
        public int minimumWeeks;
        public int maximumWeeks;
        public string[] breathingStates = Array.Empty<string>();
        public string[] feedingStates = Array.Empty<string>();
        public int version = 1;
        public bool published;
        // Optional, reviewed game card. Zero keeps ordinary learning content unchanged.
        public int journeySteps;
        public string journeyNote;

        public bool Matches(InfantRecord infant)
        {
            if (infant == null) return false;
            int week = infant.profile.developmentalWeek;
            return (minimumWeeks == 0 || week >= minimumWeeks) &&
                (maximumWeeks == 0 || (week != 0 && week <= maximumWeeks)) &&
                (breathingStates.Length == 0 || breathingStates.Contains(infant.CurrentState("breathing"))) &&
                (feedingStates.Length == 0 || feedingStates.Contains(infant.CurrentState("feeding")));
        }
    }

    [Serializable]
    public sealed class InfantRecord
    {
        public InfantProfile profile = new InfantProfile();
        public List<CareUpdate> updates = new List<CareUpdate>();

        public CareUpdate Latest(string track) => updates.Where(update => update.track == track)
            .OrderByDescending(update => ParseTime(update.effectiveAtUtc))
            .ThenByDescending(update => ParseTime(update.recordedAtUtc))
            .ThenByDescending(update => update.id, StringComparer.Ordinal).FirstOrDefault();

        public string CurrentState(string track) => Latest(track)?.state ?? "unknown";
        private static DateTimeOffset ParseTime(string value) => DateTimeOffset.Parse(value,
            System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind);
    }

    [Serializable]
    public sealed class CareDatabase
    {
        public int version = 1;
        public string selectedInfantId;
        public List<InfantRecord> infants = new List<InfantRecord>();
        public InfantRecord Selected => infants.Find(infant => infant.profile.id == selectedInfantId);
    }
}
