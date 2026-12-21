using System;
using UnityEngine;

namespace Match3.Presentation
{
    // The optional Victory Celebration presentation. BoardBootstrap celebrates a win only when one is assigned;
    // without it a win shows the outcome at once. Bootstrap shows it when a celebration starts and hides it when the
    // celebration ends, however it ends. Step 18.6.3d adds the GALACTIC BONUS banner and the Skip button, which calls
    // RequestSkip.
    public sealed class VictoryCelebrationView : MonoBehaviour
    {
        private Action onSkipRequested;

        public bool IsShowing { get; private set; }

        public void Show(Action onSkipRequested)
        {
            this.onSkipRequested = onSkipRequested ?? throw new ArgumentNullException(nameof(onSkipRequested));
            IsShowing = true;
        }

        public void Hide()
        {
            onSkipRequested = null;
            IsShowing = false;
        }

        // Ignored while hidden, so a late click cannot reach a celebration that has already ended.
        public void RequestSkip()
        {
            onSkipRequested?.Invoke();
        }
    }
}
