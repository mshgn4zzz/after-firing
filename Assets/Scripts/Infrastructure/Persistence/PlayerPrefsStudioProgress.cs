using System;
using AfterFiring.Application;
using UnityEngine;

namespace AfterFiring.Infrastructure
{
    public class PlayerPrefsStudioProgress : IStudioProgress
    {
#if UNITY_EDITOR
        public const string TestAcceptedOrdersKey = "AfterFiring.QA.AcceptedOrders";
        public const string TestProfileKey = "AfterFiring.QA.Cove.1";
#endif
        private readonly string _acceptedOrdersKey = "AfterFiring.AcceptedOrders";
        private readonly string _profileKey = "AfterFiring.Cove.1";

#if UNITY_EDITOR
        public PlayerPrefsStudioProgress()
        {
            if (UnityEngine.Application.isBatchMode)
            {
                _acceptedOrdersKey = TestAcceptedOrdersKey;
                _profileKey = TestProfileKey;
            }
        }

        public static void ClearTestProfile()
        {
            PlayerPrefs.DeleteKey(TestProfileKey);
            PlayerPrefs.DeleteKey(TestAcceptedOrdersKey);
            PlayerPrefs.Save();
        }

        public void VerifyTestProfile()
        {
            if (_profileKey != TestProfileKey || _acceptedOrdersKey != TestAcceptedOrdersKey)
            {
                throw new InvalidOperationException("The workshop smoke scenario requires an isolated test profile.");
            }
        }
#endif

        public StudioProfile Load()
        {
            string json = PlayerPrefs.GetString(_profileKey, "");

            if (string.IsNullOrEmpty(json) == false)
            {
                try
                {
                    if (json.Contains("\"Balance\"", StringComparison.Ordinal) == false)
                    {
                        json = json.Replace("\"Shells\"", "\"Balance\"");
                    }

                    return JsonUtility.FromJson<StudioProfile>(json);
                }
                catch (ArgumentException exception)
                {
                    Debug.LogWarning($"Could not read studio progress. {exception.Message}");
                }
            }

            bool isRussian = UnityEngine.Application.systemLanguage == SystemLanguage.Russian;
            var profile = new StudioProfile(isRussian);
            profile.AcceptedOrders = PlayerPrefs.GetInt(_acceptedOrdersKey, 0);
            return profile;
        }

        public void Save(StudioProfile profile)
        {
            PlayerPrefs.SetString(_profileKey, JsonUtility.ToJson(profile));
            PlayerPrefs.Save();
        }
    }
}
