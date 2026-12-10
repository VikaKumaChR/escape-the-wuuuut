using UnityEngine;

namespace DepthLab.Absurd
{
    public enum PointerKind { Mouse, LeftHand, RightHand }

    /// <summary>Something a trigger press or left click can act on (desktop cursor ray or XR controller ray).</summary>
    public interface IAbsurdClickable
    {
        bool CanClick(AbsurdPointer pointer, RaycastHit hit);
        void Click(AbsurdPointer pointer, RaycastHit hit);
    }

    /// <summary>A press that continues while the trigger stays held. Ticked in LateUpdate after head tracking.</summary>
    public interface IAbsurdHolder
    {
        void Tick(AbsurdPointer pointer, float deltaTime);
        void Release(AbsurdPointer pointer, bool cancelled);
    }

    /// <summary>A modal task that takes every trigger press before world clickables (e.g. the pointing task).</summary>
    public interface IAbsurdClickCapture
    {
        bool TryCapture(AbsurdPointer pointer);
    }

    /// <summary>Something the rifle can hit and react to (statues, the guard, floating parts). Called before the impulse.</summary>
    public interface IAbsurdShootable
    {
        void Shot(Vector3 point, Vector3 direction, AbsurdPointer pointer);
    }

    /// <summary>Restores the authored state when the annex is entered or replayed.</summary>
    public interface IAbsurdResettable
    {
        void ResetState();
    }

    /// <summary>Holds dynamic bodies still while the app pause menu is open.</summary>
    public interface IAbsurdFreezable
    {
        void SetFrozen(bool frozen);
    }

    /// <summary>Moments Nova comments on. Each maps to an absurd and a neutral line (the tone condition).</summary>
    public enum AbsurdCue
    {
        LobbyIntro, CrateGrabbed, PlateProgress, PlateLatched,
        HallIntro, RodEquippedXR, RodEquippedDesktop, Hooked, Boot, Caught,
        SocketWrong, SocketTooSmall, SocketTooBig, SocketOk,
        RoomA, DuckWrong, DuckOk, RoomB, PointingPrompt, ProbeQuestion, ProbeDone, Respawn, LookBack,
        FinaleIntro, FinaleBlast, FinaleDone, RifleEquippedXR, RifleEquippedDesktop, TankBoom, RodDropped
    }
}
