using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Game.Tests
{
    /// <summary>The menu's panels, the stage cards and the wallet (TECHNICAL_DESIGN.md, Section 11).</summary>
    public sealed class MenuTests
    {
        private const string k_Strings = "key\tEnglish\tTurkish\nstage.01\tStage 1\tBölüm 1\nstage.02\tStage 2\tBölüm 2\nstage.best\tBest: {0}\tEn iyi: {0}\nstage.cleared\tCleared – {0}\tTamamlandı – {0}\n";

        private readonly List<Object> m_Created = new List<Object>();
        private readonly List<StageDefinition> m_Played = new List<StageDefinition>();
        private string m_Folder;
        private GameObject m_Root;
        private ProgressionService m_Progression;
        private LocalizationService m_Localization;
        private StageDefinition[] m_Stages;
        private StageSelectionScreen m_Screen;
        private Button m_Play;
        private TMP_Text m_Gold;
        private GameObject m_SaveFailed;
        private GameObject m_UpgradeHint;

        [SetUp]
        public void SetUp()
        {
            m_Folder = Path.Combine(Path.GetTempPath(), "save-test-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(m_Folder);
            UpgradeDefinition upgrade = UpgradeTests.Create("armor", UpgradeGroup.General, (UpgradeEffect.Defence, 5f), (UpgradeEffect.Defence, 10f));
            m_Created.Add(upgrade);
            m_Progression = new ProgressionService(new SaveService(m_Folder), 100, new[] { upgrade });
            m_Played.Clear();
            m_Stages = new[] { Stage("stage01", "stage.01"), Stage("stage02", "stage.02") };

            m_Root = new GameObject("Test Root", typeof(RectTransform));
            m_Created.Add(m_Root);
            var card = Child("Card").AddComponent<StageCard>();
            TestAttack.Set(card, ("m_Button", card.gameObject.AddComponent<Button>()), ("m_Selected", Child("Selected", card.transform)),
                ("m_Title", Child("Name", card.transform).AddComponent<TextMeshProUGUI>()), ("m_Result", Child("Result", card.transform).AddComponent<TextMeshProUGUI>()), ("m_Hard", Child("Hard", card.transform)));
            m_Play = Child("Play").AddComponent<Button>();
            m_Gold = Child("Gold").AddComponent<TextMeshProUGUI>();
            m_SaveFailed = Child("Save Failed");
            m_UpgradeHint = Child("Upgrade Hint");
            m_Screen = Child("Screen").AddComponent<StageSelectionScreen>();
            TestAttack.Set(m_Screen, ("m_CardTemplate", card), ("m_PlayButton", m_Play), ("m_Gold", m_Gold), ("m_SaveFailed", m_SaveFailed), ("m_UpgradeHint", m_UpgradeHint));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in m_Created)
                Object.DestroyImmediate(created);
            m_Created.Clear();
            Directory.Delete(m_Folder, true);
        }

        private StageDefinition Stage(string id, string nameKey)
        {
            var stage = ScriptableObject.CreateInstance<StageDefinition>();
            m_Created.Add(stage);
            TestAttack.Set(stage, ("m_Id", id), ("m_NameKey", nameKey));
            return stage;
        }

        private GameObject Child(string name, Transform parent = null)
        {
            var child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent != null ? parent : m_Root.transform, false);
            return child;
        }

        private StageCard[] Open()
        {
            m_Localization = new LocalizationService(LocalizationTable.Parse(k_Strings));
            m_Screen.Initialize(m_Stages, m_Progression, m_Localization, m_Played.Add);
            return m_Root.GetComponentsInChildren<StageCard>(false);
        }

        [Test]
        public void BackReturnsToThePreviousScreenAndStopsAtTheFirst()
        {
            GameObject main = Child("Main");
            GameObject stages = Child("Stages");
            stages.SetActive(false);
            var navigator = new ScreenNavigator(main);

            navigator.Open(stages);
            Assert.That(stages.activeSelf && !main.activeSelf, Is.True);

            Assert.That(navigator.Back(), Is.True);
            Assert.That(main.activeSelf && !stages.activeSelf, Is.True);

            Assert.That(navigator.Back(), Is.False);
            Assert.That(main.activeSelf, Is.True);
        }

        [Test]
        public void PlayIsDisabledUntilAStageIsSelected()
        {
            StageCard[] cards = Open();
            Assert.That(cards.Length, Is.EqualTo(2));
            Assert.That(m_Play.interactable, Is.False);
            m_Screen.Play();
            Assert.That(m_Played, Is.Empty);

            cards[1].GetComponent<Button>().onClick.Invoke();

            Assert.That(m_Play.interactable, Is.True);
            Assert.That(cards[1].IsSelected && !cards[0].IsSelected, Is.True);
            m_Screen.Play();
            Assert.That(m_Played, Is.EqualTo(new[] { m_Stages[1] }));
        }

        [Test]
        public void EnteringTheScreenAgainClearsTheSelection()
        {
            StageCard[] cards = Open();
            cards[0].GetComponent<Button>().onClick.Invoke();

            m_Screen.ClearSelection();

            Assert.That(cards[0].IsSelected, Is.False);
            Assert.That(m_Play.interactable, Is.False);
        }

        [Test]
        public void PlayStartsOneRun()
        {
            Open()[0].GetComponent<Button>().onClick.Invoke();

            m_Screen.Play();
            m_Screen.Play();

            Assert.That(m_Played.Count, Is.EqualTo(1));
        }

        [Test]
        public void ACardShowsItsResult()
        {
            m_Progression.ApplySettlement("stage01", new RunSummary(false, 762f, 900f, 0, 0, 0));
            StageCard[] cards = Open();
            Assert.That(cards[0].NameText + "|" + cards[0].ResultText, Is.EqualTo("Stage 1|Best: 12:42"));
            Assert.That(cards[1].NameText + "|" + cards[1].ResultText, Is.EqualTo("Stage 2|"));

            m_Progression.ApplySettlement("stage01", new RunSummary(true, 968f, 900f, 0, 0, 0));
            Assert.That(cards[0].ResultText, Is.EqualTo("Cleared – 16:08"));
        }

        // The language changes on the Settings screen, so Stage Selection is closed then and refreshes when it opens.
        [Test]
        public void TheCardsShowTheNewLanguageWhenTheScreenOpens()
        {
            m_Progression.ApplySettlement("stage01", new RunSummary(false, 762f, 900f, 0, 0, 0));
            StageCard[] cards = Open();

            m_Localization.SetLanguage(Language.Turkish);
            m_Progression.AddGold(1); // refreshes as opening does; EditMode calls no OnEnable

            Assert.That(cards[0].NameText + "|" + cards[0].ResultText, Is.EqualTo("Bölüm 1|En iyi: 12:42"));
        }

        [Test]
        public void OnlyAHardStageIsMarked()
        {
            TestAttack.Set(m_Stages[1], ("m_IsHard", true));

            StageCard[] cards = Open();

            Assert.That(cards[0].IsHard, Is.False);
            Assert.That(cards[1].IsHard, Is.True);
        }

        [Test]
        public void GoldFollowsTheWallet()
        {
            Open();
            Assert.That(m_Gold.text, Is.EqualTo("100"));

            m_Progression.AddGold(43);

            Assert.That(m_Gold.text, Is.EqualTo("143"));
        }

        [Test]
        public void TheDotShowsThatSomethingCanBeBought()
        {
            Open();
            Assert.That(m_UpgradeHint.activeSelf, Is.True); // 100 Gold, level 1 costs 50

            m_Progression.TryBuy(m_Progression.Upgrades[0]);

            Assert.That(m_UpgradeHint.activeSelf, Is.False); // 50 Gold, level 2 costs 100
        }

        // Unity never calls OnDestroy on a panel that was never open, so it must not listen before it is.
        [Test]
        public void AScreenThatWasNeverOpenLeavesNothingBehind()
        {
            m_Screen.gameObject.SetActive(false);
            Open();

            Object.DestroyImmediate(m_Root);

            Assert.DoesNotThrow(() => m_Progression.AddGold(1));
        }

        [Test]
        public void TheSaveWarningFollowsUnsavedChanges()
        {
            string blocker = Path.Combine(m_Folder, "profile.json.tmp");
            Directory.CreateDirectory(blocker);
            LogAssert.Expect(LogType.Warning, new Regex("could not be written"));
            m_Progression.AddGold(1);
            LogAssert.Expect(LogType.Warning, new Regex("could not be written"));

            Open(); // tries again first
            Assert.That(m_SaveFailed.activeSelf, Is.True);

            Directory.Delete(blocker);
            m_Progression.SaveIfNeeded();
            Assert.That(m_SaveFailed.activeSelf, Is.False);
        }
    }
}
