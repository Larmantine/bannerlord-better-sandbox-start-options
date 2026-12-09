using SandboxStartCustomization.Applier;
using SandboxStartCustomization.AutoTest;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace SandboxStartCustomization
{
    /// <summary>
    /// Module entry point. The start options provider (<c>Options\SscStartOptionsProvider</c>) needs no registration:
    /// the game finds it by its attribute. The applier runs in campaign games only. The R3 runner (D-006) exists only
    /// when <c>SSC_AUTOTEST=1</c>; otherwise <see cref="_autoTest"/> stays null and the two hooks below do nothing.
    /// </summary>
    public sealed class SubModule : MBSubModuleBase
    {
        private AutoTestRunner _autoTest;

        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
            _autoTest = AutoTestRunner.CreateFromEnvironment();
        }

        public override void OnInitialState()
        {
            base.OnInitialState();
            _autoTest?.OnInitialState();
        }

        protected override void OnApplicationTick(float dt)
        {
            base.OnApplicationTick(dt);
            _autoTest?.OnApplicationTick();
        }

        protected override void OnGameStart(Game game, IGameStarter gameStarterObject)
        {
            base.OnGameStart(game, gameStarterObject);
            if (game.GameType is Campaign && gameStarterObject is CampaignGameStarter campaignStarter)
            {
                campaignStarter.AddBehavior(new SscStartApplierBehavior());
            }
        }
    }
}
