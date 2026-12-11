using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using SandBox;
using SandBox.AdvancedStartOptions;
using SandboxStartCustomization.Applier;
using SandboxStartCustomization.Core;
using SandboxStartCustomization.Core.AutoTest;
using SandboxStartCustomization.Logging;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.AdvancedStartOptions;
using TaleWorlds.CampaignSystem.CharacterCreationContent;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ObjectSystem;

namespace SandboxStartCustomization.AutoTest
{
    /// <summary>
    /// The R3 runner (D-006, plan r3-autotest step 3). It exists only when <see cref="AutoTestGate"/> is on. It starts one
    /// sandbox game with a scenario's start options the way the screen's Confirm does, skips the intro video and ends
    /// character creation the way its last stage does (facts section 14), lets the start apply, probes the world,
    /// writes the results file and quits the game. Each phase has a time limit; the script's limit is longer (S1, S9).
    /// </summary>
    internal sealed class AutoTestRunner
    {
        private const int MenuSettleTicks = 120;
        private const int CreationSettleTicks = 30;
        private const int MapSettleTicks = 60;

        private readonly string _scenarioPath;
        private readonly string _resultPath;
        private readonly List<string> _lines = new List<string>();
        private Scenario _scenario;
        private Phase _phase = Phase.Menu;
        private DateTime _phaseStartedUtc;
        private bool _menuReached;
        private int _ticksInState;
        private bool _videoSkipped;

        private AutoTestRunner(string scenarioPath, string resultPath)
        {
            _scenarioPath = scenarioPath;
            _resultPath = resultPath;
        }

        private enum Phase
        {
            Menu,
            Start,
            Map,
            Done,
        }

        /// <summary>The runner when <c>SSC_AUTOTEST=1</c>, otherwise null: normal play creates nothing.</summary>
        public static AutoTestRunner CreateFromEnvironment()
        {
            if (!AutoTestGate.IsEnabled(Environment.GetEnvironmentVariable(AutoTestGate.Variable)))
            {
                return null;
            }

            return new AutoTestRunner(
                Environment.GetEnvironmentVariable(AutoTestGate.ScenarioVariable),
                Environment.GetEnvironmentVariable(AutoTestGate.ResultVariable));
        }

        public void OnInitialState()
        {
            if (_menuReached)
            {
                return;
            }

            _menuReached = true;
            _lines.Add("scenario = " + Path.GetFileNameWithoutExtension(_scenarioPath ?? "(none)"));
            EnterPhase(Phase.Menu);
        }

        public void OnApplicationTick()
        {
            if (!_menuReached || _phase == Phase.Done)
            {
                return;
            }

            try
            {
                Step();
            }
            catch (Exception exception)
            {
                Finish("ERROR", "phase " + _phase + ": " + exception);
            }
        }

        private static TimeSpan Limit(Phase phase)
        {
            switch (phase)
            {
                case Phase.Menu:
                    return TimeSpan.FromMinutes(3);
                case Phase.Start:
                    return TimeSpan.FromMinutes(6);
                default:
                    return TimeSpan.FromMinutes(2);
            }
        }

        private void Step()
        {
            if (DateTime.UtcNow - _phaseStartedUtc > Limit(_phase))
            {
                Finish("ERROR", "phase " + _phase + " passed its limit of " + Limit(_phase).TotalMinutes.ToString(CultureInfo.InvariantCulture) + " minutes");
                return;
            }

            GameState state = GameStateManager.Current?.ActiveState;
            switch (_phase)
            {
                case Phase.Menu:
                    _ticksInState = state is InitialState ? _ticksInState + 1 : 0;
                    if (_ticksInState >= MenuSettleTicks)
                    {
                        StartGame();
                    }

                    break;
                case Phase.Start:
                    if (state is VideoPlaybackState video)
                    {
                        if (!_videoSkipped)
                        {
                            _videoSkipped = true;
                            Log("intro video skipped");
                            video.OnVideoFinished();
                        }
                    }
                    else if (state is CharacterCreationState creation && creation.CharacterCreationManager.CurrentStage != null)
                    {
                        _ticksInState++;
                        if (_ticksInState >= CreationSettleTicks)
                        {
                            EndCharacterCreation(creation);
                        }
                    }

                    break;
                case Phase.Map:
                    _ticksInState = state is MapState ? _ticksInState + 1 : 0;
                    if (_ticksInState >= MapSettleTicks)
                    {
                        ProbeAndFinish();
                    }

                    break;
            }
        }

        /// <summary>Builds the options as the screen does, checks every requested one against the final values (S7), starts the game.</summary>
        private void StartGame()
        {
            if (string.IsNullOrEmpty(_scenarioPath) || !File.Exists(_scenarioPath))
            {
                throw new ScenarioException("scenario file not found: '" + _scenarioPath + "'");
            }

            _scenario = Scenario.Parse(Path.GetFileNameWithoutExtension(_scenarioPath), File.ReadAllLines(_scenarioPath));
            AdvancedStartOptions options = AdvancedStartOptionsManager.CreateCampaignStartOptions();
            foreach (KeyValuePair<string, string> requested in _scenario.Options)
            {
                AdvancedStartOption option = options.GetOption(requested.Key)
                    ?? throw new ScenarioException("unknown option '" + requested.Key + "'");
                SetValue(option, requested.Value);
            }

            // The screen's list rows write their selected item when they are built (SelectorVM.Refresh fires the change
            // callback; a value that is none of the items selects the first), and a refresh moves a disabled selection to
            // the next allowed item. Vanilla relies on it: a King start with no KingdomId throws in StartGameAsRuler
            // (R3 plan S13, facts section 14). So every list option the scenario leaves alone gets what the screen gives.
            foreach (AdvancedStartOption option in options.GetAllOptions())
            {
                if (option is ListAdvancedStartOption list && _scenario.Options.All(requested => requested.Key != list.StringId))
                {
                    SelectLikeTheScreen(list, options);
                }
            }

            foreach (KeyValuePair<string, string> requested in _scenario.Options)
            {
                AdvancedStartOption option = options.GetOption(requested.Key);
                if (option.GetIsHidden(options))
                {
                    throw new ScenarioException("option '" + requested.Key + "' is hidden by the other values");
                }

                if (option is ListAdvancedStartOption list && list.GetItemCondition(requested.Value, options, out TextObject reason))
                {
                    throw new ScenarioException("item '" + requested.Value + "' of option '" + requested.Key + "' is disabled: " + reason);
                }
            }

            AdvancedStartOptionsData data = options.GetChangedOptions();
            EnterPhase(Phase.Start);
            Log("starting a new sandbox game");
            MBGameManager.StartNewGame(new SandBoxGameManager(() => new Campaign(CampaignGameMode.Campaign, data)));
        }

        /// <summary>
        /// What a list row of the screen ends up with: its value, or the first item when the value is none of the items,
        /// moved on to the next allowed item when that one is disabled (<c>SelectorVM.ExecuteSelectNextItem</c>). When every
        /// item is disabled, the selection stays, as on the screen.
        /// </summary>
        private static void SelectLikeTheScreen(ListAdvancedStartOption list, AdvancedStartOptions options)
        {
            var items = list.GetItems();
            if (items.Count == 0)
            {
                return;
            }

            string value = list.GetValue<string>();
            int selected = 0;
            for (int index = 0; index < items.Count; index++)
            {
                if (items[index].Identifier == value)
                {
                    selected = index;
                    break;
                }
            }

            for (int step = 0; step < items.Count; step++)
            {
                int index = (selected + step) % items.Count;
                if (!list.GetItemCondition(items[index].Identifier, options, out _))
                {
                    selected = index;
                    break;
                }
            }

            list.SetValue(items[selected].Identifier);
        }

        private static void SetValue(AdvancedStartOption option, string text)
        {
            switch (option.Value)
            {
                case AdvancedStartData<bool> _:
                    option.SetValue(Parse<bool>(text, bool.TryParse, option));
                    break;
                case AdvancedStartData<string> _:
                    if (option is ListAdvancedStartOption list && list.GetItems().All(item => item.Identifier != text))
                    {
                        throw new ScenarioException("option '" + option.StringId + "' has no item '" + text + "'");
                    }

                    option.SetValue(text);
                    break;
                case AdvancedStartData<int> _:
                    option.SetValue(Parse<int>(text, (string s, out int v) => int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v), option));
                    break;
                case AdvancedStartData<uint> _:
                    option.SetValue(Parse<uint>(text, (string s, out uint v) => uint.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v), option));
                    break;
                case AdvancedStartData<float> _:
                    option.SetValue(Parse<float>(text, (string s, out float v) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v), option));
                    break;
                default:
                    throw new ScenarioException("option '" + option.StringId + "' has a value type R3 cannot set");
            }
        }

        private delegate bool TryParser<T>(string text, out T value);

        private static T Parse<T>(string text, TryParser<T> tryParse, AdvancedStartOption option)
        {
            if (tryParse(text, out T value))
            {
                return value;
            }

            throw new ScenarioException("option '" + option.StringId + "' cannot take '" + text + "'");
        }

        /// <summary>
        /// Ends creation as its last stage does (facts section 14). Culture, sex and age come first: the applier reads them
        /// at index 9, inside <c>FinalizeCharacterCreationState</c> (S4).
        /// </summary>
        private void EndCharacterCreation(CharacterCreationState creation)
        {
            CharacterCreationManager manager = creation.CharacterCreationManager;
            CultureObject culture = MBObjectManager.Instance.GetObject<CultureObject>(_scenario.Culture)
                ?? throw new ScenarioException("unknown culture '" + _scenario.Culture + "'");
            manager.CharacterCreationContent.SetSelectedCulture(culture, manager);
            CharacterObject player = CharacterObject.PlayerCharacter;
            player.UpdatePlayerCharacterBodyProperties(Hero.MainHero.BodyProperties, player.Race, _scenario.IsFemale);
            Hero.MainHero.SetBirthDay(CampaignTime.YearsFromNow(-_scenario.Age));

            manager.ApplyFinalEffects();
            creation.FinalizeCharacterCreationState();
            Log("character creation ended");
            EnterPhase(Phase.Map);
        }

        private void ProbeAndFinish()
        {
            SscStartApplierBehavior applier = Campaign.Current.GetCampaignBehavior<SscStartApplierBehavior>();
            StartReport report = applier?.LastReport;
            Dictionary<string, long> actual = WorldProbe.Read(report, applier?.LastOutfits, applier?.LastDressed);
            CheckResult checks = ScenarioCheck.Evaluate(_scenario.Expectations, actual);

            _lines.AddRange(actual
                .OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .Select(pair => "actual." + pair.Key + " = " + pair.Value.ToString(CultureInfo.InvariantCulture)));
            _lines.AddRange(checks.Lines);
            int number = 0;
            foreach (TextLine line in report?.Lines ?? Array.Empty<TextLine>())
            {
                number++;
                _lines.Add("report." + number.ToString(CultureInfo.InvariantCulture) + " = " + OneLine(TextRenderer.Render(line).ToString()));
            }

            Finish(checks.Passed ? "PASS" : "FAIL", null);
        }

        private void EnterPhase(Phase phase)
        {
            _phase = phase;
            _phaseStartedUtc = DateTime.UtcNow;
            _ticksInState = 0;
            _lines.Add("phase = " + phase.ToString().ToLowerInvariant());
            Write();
        }

        /// <summary>Writes the verdict once and quits. The phase is Done first, so a failure here cannot loop.</summary>
        private void Finish(string verdict, string error)
        {
            if (_phase == Phase.Done)
            {
                return;
            }

            _phase = Phase.Done;
            if (error != null)
            {
                _lines.Add("error = " + OneLine(error));
            }

            _lines.Add("verdict = " + verdict);
            Write();
            Log("verdict " + verdict + (error != null ? ": " + error : string.Empty));
            TaleWorlds.Engine.Utilities.QuitGame();
        }

        /// <summary>Writes the whole file through a temporary file, so the script never reads half a file.</summary>
        private void Write()
        {
            if (string.IsNullOrEmpty(_resultPath))
            {
                Log("no results file set (" + AutoTestGate.ResultVariable + ")");
                return;
            }

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_resultPath));
                string temporary = _resultPath + ".tmp";
                File.WriteAllLines(temporary, _lines);
                if (File.Exists(_resultPath))
                {
                    File.Delete(_resultPath);
                }

                File.Move(temporary, _resultPath);
            }
            catch (Exception exception)
            {
                Log("cannot write the results file: " + exception.Message);
            }
        }

        private static string OneLine(string text)
        {
            return text.Replace("\r", " ").Replace("\n", " ");
        }

        /// <summary>Through the bug-report log, so exception text is scrubbed too (release review F8).</summary>
        private static void Log(string message)
        {
            BugReportLog.Write("R3: " + message);
        }
    }
}
