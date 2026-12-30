using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace RocketRescue.Player
{
    public sealed class AstronautAnimationDriver : MonoBehaviour
    {
        const string ResourcePath = "Art/Characters/Astronaut";

        PlayableGraph graph;
        AnimationClipPlayable walkPlayable;
        Transform trackedRoot;
        Vector3 previousPosition;
        float travelledDistance;
        float walkClipLength;

        public void Initialize(Transform playerRoot)
        {
            trackedRoot = playerRoot;
            previousPosition = playerRoot.position;

            Animator animator = GetComponentInChildren<Animator>(true);
            AnimationClip walkClip = FindWalkClip();
            if (animator == null || walkClip == null)
            {
                Debug.LogWarning("Astronaut Animator or walk animation was not found.");
                return;
            }

            graph = PlayableGraph.Create($"Astronaut Animation {playerRoot.name}");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            walkPlayable = AnimationClipPlayable.Create(graph, walkClip);
            walkPlayable.SetApplyFootIK(true);
            walkPlayable.SetSpeed(0d);
            AnimationPlayableOutput.Create(graph, "Astronaut", animator).SetSourcePlayable(walkPlayable);
            graph.Play();

            // The imported asset has no separate idle clip. A neutral frame from the
            // walk cycle avoids displaying the bind pose while the player is still.
            walkClipLength = walkClip.length;
            walkPlayable.SetTime(walkClipLength * 0.15f);
        }

        void Update()
        {
            if (!graph.IsValid() || trackedRoot == null) return;

            Vector3 displacement = trackedRoot.position - previousPosition;
            displacement.y = 0f;
            float distance = displacement.magnitude;
            previousPosition = trackedRoot.position;

            if (distance > 0.0005f)
            {
                // Advance the gait from distance travelled instead of frame time.
                // The 4.23 s source clip covers roughly four steps (about 5.6 m).
                // Trimming its endpoints also removes the tiny pause at the loop seam.
                travelledDistance += distance;
                float phase = Mathf.Repeat(travelledDistance / 5.6f, 1f);
                float clipTime = Mathf.Lerp(walkClipLength * 0.04f, walkClipLength * 0.96f, phase);
                walkPlayable.SetTime(clipTime);
            }
        }

        void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
        }

        static AnimationClip FindWalkClip()
        {
            AnimationClip[] clips = Resources.LoadAll<AnimationClip>(ResourcePath);
            foreach (AnimationClip clip in clips)
                if (clip != null && clip.name.ToLowerInvariant().Contains("walk")) return clip;
            return clips.Length > 0 ? clips[0] : null;
        }
    }
}
