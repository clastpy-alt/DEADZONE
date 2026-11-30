using System.Collections;
using Deadzone.Combat;
using Deadzone.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Deadzone.Visuals
{
    /// <summary>DZ-023: Battle.unity runs a short walker presentation, then the same BattleService path as the Base UI (CombatEngine simulation).</summary>
    public sealed class BattleSceneBootstrap : MonoBehaviour
    {
        [SerializeField] private float presentationSeconds = 1.35f;

        private GameObject stageRoot;
        private WorldMapZombieCrowd crowd;

        private void Start() => StartCoroutine(Run());

        private IEnumerator Run()
        {
            Game.EnsureInitialized();

            int walkers = ResolveWalkerCount();
            stageRoot = BattlePresentationStage.Build(walkers, out _, out crowd);

            float elapsed = 0f;
            while (elapsed < presentationSeconds)
            {
                if (crowd != null && crowd.IsUsable) crowd.Tick(elapsed, false, null);
                elapsed += Time.deltaTime;
                yield return null;
            }

            BattleBlockReason reason = BattleBlockReason.None;
            BattleReportData report = null;
            if (BattlePresentationSession.PendingStage > 0)
            {
                int stage = BattlePresentationSession.PendingStage;
                BattlePresentationSession.ClearPending();
                reason = Game.Battles.FightStage(stage, out report);
            }
            else if (BattlePresentationSession.PendingDefenseWave)
            {
                BattlePresentationSession.ClearPending();
                reason = Game.Battles.DefendWave(out report);
            }

            BattlePresentationSession.SetResult(reason, report);

            crowd?.Dispose();
            crowd = null;
            if (stageRoot != null) Destroy(stageRoot);

            SceneLoader.Load(SceneNames.Base);
        }

        private static int ResolveWalkerCount()
        {
            if (BattlePresentationSession.PendingStage > 0)
            {
                StageDefinition def = StageCatalog.Get(BattlePresentationSession.PendingStage);
                return BattlePresentationSession.WalkerDisplayCount(def);
            }

            if (BattlePresentationSession.PendingDefenseWave)
            {
                int wave = Game.IsInitialized ? Game.Battles.Progress.defenseWave : 1;
                StageDefinition def = BattleService.WaveDefinition(wave);
                return BattlePresentationSession.WalkerDisplayCount(def);
            }

            return BattlePresentationSession.LastWalkerDisplayCount;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureOnBattleScene()
        {
            Scene active = SceneManager.GetActiveScene();
            if (active.name != SceneNames.Battle) return;
            if (FindFirstObjectByType<BattleSceneBootstrap>() != null) return;
            new GameObject("BattleSceneBootstrap").AddComponent<BattleSceneBootstrap>();
        }
    }
}