using System;
using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>
    /// Direction arrows painted on the annex walls. Each group shows only while it is useful (from one stage up to
    /// another), so an arrow never points at a door that is still shut for the player's current task.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AbsurdGuideArrows : MonoBehaviour
    {
        [Serializable]
        public sealed class Group
        {
            public GameObject arrows;
            public AbsurdStage from = AbsurdStage.Plate;
            public AbsurdStage until = AbsurdStage.Done;
        }

        public AbsurdAnnex annex;
        public Group[] groups = new Group[0];

        private AbsurdStage shown = (AbsurdStage)(-1);

        private void OnEnable()
        {
            shown = (AbsurdStage)(-1);
            Refresh();
        }

        private void LateUpdate()
        {
            Refresh();
        }

        /// <summary>Shows the groups for the annex's current stage.</summary>
        public void Refresh()
        {
            AbsurdStage stage = annex != null ? annex.Stage : AbsurdStage.Plate;
            if (stage == shown) return;
            shown = stage;
            foreach (Group group in groups)
                if (group != null && group.arrows != null)
                    group.arrows.SetActive(stage >= group.from && stage <= group.until);
        }
    }
}
