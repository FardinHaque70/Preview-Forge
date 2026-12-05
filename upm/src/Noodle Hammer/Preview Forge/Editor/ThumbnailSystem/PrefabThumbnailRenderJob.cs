using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
// Runs a thumbnail render as a resumable routine so a heavy render can be spread across editor updates
// instead of blocking one update. Routines yield null at checkpoints, may yield nested routines, and yield
// WaitForNextEditorUpdate when they need the engine to run a frame first (GPU-simulated VFX).

namespace NoodleHammer.PreviewForge.Editor
{
    internal sealed class PrefabThumbnailRenderJob : IDisposable
    {
        // Ends the current slice; the routine resumes on a later editor update.
        internal static readonly object WaitForNextEditorUpdate = new object();

        private readonly Stack<IEnumerator> _routines = new Stack<IEnumerator>(8);
        private readonly Func<Texture2D> _takeResult;
        private readonly Action _cleanup;
        private readonly Action _onTimedOut;
        private readonly double _timeoutSeconds;
        private double _workSeconds;
        private Texture2D _result;
        private bool _cleanedUp;

        public PrefabThumbnailRenderJob(
            IEnumerator routine,
            Func<Texture2D> takeResult,
            Action cleanup,
            double timeoutSeconds,
            Action onTimedOut)
        {
            if (routine != null)
                _routines.Push(routine);

            _takeResult = takeResult;
            _cleanup = cleanup;
            _timeoutSeconds = timeoutSeconds;
            _onTimedOut = onTimedOut;
        }

        public bool IsDone { get; private set; }

        #region Stepping

        // Advances the render until it finishes or the slice runs out. Returns true once the job is done.
        // The timeout counts only time spent inside Step, so a render spread over many updates is judged
        // by its cost, not by how long it waited between updates.
        public bool Step(double sliceSeconds)
        {
            if (IsDone)
                return true;

            double sliceStart = EditorApplication.timeSinceStartup;
            try
            {
                while (_routines.Count > 0)
                {
                    IEnumerator top = _routines.Peek();
                    if (!top.MoveNext())
                    {
                        _routines.Pop();
                        (top as IDisposable)?.Dispose();
                        continue;
                    }

                    if (top.Current is IEnumerator nested)
                    {
                        _routines.Push(nested);
                        continue;
                    }

                    double now = EditorApplication.timeSinceStartup;
                    if (ReferenceEquals(top.Current, WaitForNextEditorUpdate))
                    {
                        _workSeconds += now - sliceStart;
                        return false;
                    }

                    if (_workSeconds + (now - sliceStart) >= _timeoutSeconds)
                    {
                        _onTimedOut?.Invoke();
                        Finish(keepResult: false);
                        return true;
                    }

                    if (now - sliceStart >= sliceSeconds)
                    {
                        _workSeconds += now - sliceStart;
                        return false;
                    }
                }

                _result = _takeResult?.Invoke();
                Finish(keepResult: true);
            }
            catch (Exception)
            {
                // A broken prefab only loses its thumbnail; the caller records the failure.
                Finish(keepResult: false);
            }

            return true;
        }

        public void RunToCompletion()
        {
            Step(double.MaxValue);
        }

        // Hands the finished texture to the caller, who then owns it.
        public Texture2D TakeResult()
        {
            Texture2D result = _result;
            _result = null;
            return result;
        }

        #endregion

        #region Cleanup

        public void Dispose()
        {
            Finish(keepResult: false);
            if (_result != null)
            {
                UnityEngine.Object.DestroyImmediate(_result);
                _result = null;
            }
        }

        private void Finish(bool keepResult)
        {
            IsDone = true;
            while (_routines.Count > 0)
            {
                try
                {
                    (_routines.Pop() as IDisposable)?.Dispose();
                }
                catch (Exception)
                {
                }
            }

            if (!keepResult && _result != null)
            {
                UnityEngine.Object.DestroyImmediate(_result);
                _result = null;
            }

            if (_cleanedUp)
                return;

            _cleanedUp = true;
            try
            {
                _cleanup?.Invoke();
            }
            catch (Exception)
            {
            }
        }

        #endregion
    }
}
