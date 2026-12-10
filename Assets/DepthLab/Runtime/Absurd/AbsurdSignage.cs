using UnityEngine;

namespace DepthLab.Absurd
{
    /// <summary>
    /// Routes the annex's instructions to the wall terminal of the zone the player is in (or the nearest one), in place
    /// of the old following tutor. Presenting a line is instant, so the tasks a line arms are armed at once.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AbsurdSignage : MonoBehaviour
    {
        public AbsurdAnnex annex;
        public AbsurdSignBoard[] boards = new AbsurdSignBoard[0];

        public AbsurdSignBoard Show(AbsurdCue cue)
        {
            AbsurdSignBoard board = Pick();
            if (board == null) return null;
            board.Show(cue, AbsurdConditions.AbsurdTone);
            if (annex != null && annex.Sfx != null) annex.Sfx.Play(SfxKind.UiAlert, board.transform.position, .55f);
            return board;
        }

        private AbsurdSignBoard Pick()
        {
            if (annex == null || boards == null) return null;
            Vector3 headPosition = annex.App != null && annex.App.headCamera != null ? annex.App.Head.position : transform.position;
            AbsurdZone zone = AbsurdLayout.ZoneAt(annex.transform.InverseTransformPoint(headPosition));
            bool roomB = annex.room != null && annex.room.IsRoomB;
            foreach (AbsurdSignBoard board in boards)
                if (board != null && board.zone == zone && (zone != AbsurdZone.Room || board.roomB == roomB) &&
                    board.gameObject.activeInHierarchy)
                    return board;
            // Outside every zone (or no terminal there): the nearest active terminal.
            Vector3 head = annex.App != null && annex.App.headCamera != null ? annex.App.Head.position : transform.position;
            AbsurdSignBoard nearest = null;
            float best = float.MaxValue;
            foreach (AbsurdSignBoard board in boards)
            {
                if (board == null || !board.gameObject.activeInHierarchy) continue;
                float distance = (board.transform.position - head).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                nearest = board;
            }
            return nearest;
        }
    }
}
