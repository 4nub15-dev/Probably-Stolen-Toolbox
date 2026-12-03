using UnityEngine;

namespace PSLivestockIdentifier
{
    // A lightweight main-thread poll is used because the game's save-completed
    // console line is conditional on verbose logging. No native save methods
    // are patched or invoked by this component.
    public sealed class EnrichedSavePollDriver : MonoBehaviour
    {
        internal EnrichedSaveObserverV025 Owner;

        private void Update()
        {
            if (Owner != null) Owner.Tick();
        }
    }
}
