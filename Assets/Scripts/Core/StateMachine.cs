using System;
using System.Collections.Generic;

/// <summary>
/// Generic Finite State Machine.
/// Transitions are explicit, validated (no re-entry to the same state),
/// and raise an OnTransition event so listeners can react without polling.
///
/// Usage:
///   var fsm = new StateMachine&lt;PuzzleState&gt;(PuzzleState.Locked);
///   fsm.OnTransition += (from, to) => Debug.Log($"{from} → {to}");
///   fsm.TransitionTo(PuzzleState.Active);
/// </summary>
public sealed class StateMachine<TState> where TState : struct, Enum
{
    public TState Current { get; private set; }

    /// <summary>Fires after every successful state transition: (previousState, newState).</summary>
    public event Action<TState, TState> OnTransition;

    public StateMachine(TState initialState)
    {
        Current = initialState;
    }

    /// <summary>
    /// Moves to <paramref name="next"/>.
    /// Returns false and does nothing if already in that state.
    /// </summary>
    public bool TransitionTo(TState next)
    {
        if (EqualityComparer<TState>.Default.Equals(Current, next))
            return false;

        TState previous = Current;
        Current = next;
        OnTransition?.Invoke(previous, next);
        return true;
    }

    public bool Is(TState state)    => EqualityComparer<TState>.Default.Equals(Current, state);
    public bool IsNot(TState state) => !Is(state);

    public override string ToString() => Current.ToString();
}
