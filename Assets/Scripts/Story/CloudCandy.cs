using System.Collections.Generic;
using Game.Combat;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Game.Story
{
    /// <summary>
    /// The candy a cloud fish tosses (user 2026-12-25, Cloud Fishing Settings: Candy Catch). It is a real candy (Candy_1 ...
    /// Candy_8) that sleeps until a free hand grips it: no physics, it touches nothing, can't break or be eaten, and nothing
    /// that collects candies sees it. The grip is the game's own (the hand's near grab on the candy's own grab), so there is
    /// nothing to hand over: from then on it is an ordinary candy in that hand. Only near, never from afar, never with a
    /// full hand, never while the game is paused.
    /// It stays on the candy to put its body right the first time it is let go, to keep its colours on the dark path (its
    /// own look again when the light is back), and to go when another save is played.
    /// </summary>
    public sealed class CloudCandy : MonoBehaviour
    {
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private const string Holder = "CurrentlySpawnedStuffs";

        /// <summary>It was gripped (once; it stays true after it's let go).</summary>
        public bool Caught { get; private set; }
        public bool Held => grab != null && grab.isSelected;
        /// <summary>A hand may grip it now.</summary>
        public bool Open { get; set; }
        /// <summary>The hand that caught it, as it did.</summary>
        public event System.Action<XRBaseInputInteractor> Taken;

        private CloudFishingSettings settings;
        private XRGrabInteractable grab;
        private Rigidbody body;
        private LayerMask bumpsWas;
        private string realName;
        private readonly List<PlayMakerFSM> asleep = new List<PlayMakerFSM>();
        private Renderer look;
        private Color ownGlow;
        private float lit;
        private MaterialPropertyBlock block;
        private bool glowing, awake;
        private float caughtAt;
        private int slot;

        /// <summary>A sleeping copy of this candy, hidden, under this parent. Null if it isn't a candy to grip.</summary>
        public static CloudCandy Make(GameObject prefab, Transform under, CloudFishingSettings settings)
        {
            if (prefab == null) return null;
            // (Made under a parent that's off, so it sleeps before anything in it starts.)
            var nest = new GameObject("Nest");
            nest.SetActive(false);
            var go = Instantiate(prefab, nest.transform);
            CloudCandy candy = null;
            if (go.TryGetComponent<XRGrabInteractable>(out var grab) && go.TryGetComponent<Rigidbody>(out var body))
            {
                candy = go.AddComponent<CloudCandy>();
                candy.settings = settings;
                candy.grab = grab;
                candy.body = body;
                candy.Sleep(prefab.name);
                go.transform.SetParent(under, false);
                go.transform.localPosition = Vector3.down * 30f;
            }
            Destroy(nest);
            return candy;
        }

        private void Sleep(string candyName)
        {
            realName = candyName + "(Clone)";
            name = "Cloud_Candy";
            foreach (var fsm in GetComponents<PlayMakerFSM>())
            {
                if (!fsm.enabled) continue;
                fsm.enabled = false;
                asleep.Add(fsm);
            }
            body.isKinematic = true;
            bumpsWas = body.excludeLayers;
            body.excludeLayers = ~0;
            grab.selectFilters.Add(new XRSelectFilterDelegate((hand, _) => MayGrip(hand)));
            grab.hoverFilters.Add(new XRHoverFilterDelegate((hand, _) => MayGrip(hand)));
            look = GetComponent<Renderer>();
            if (look != null && look.sharedMaterial != null && look.sharedMaterial.HasProperty(EmissionId)) ownGlow = look.sharedMaterial.GetColor(EmissionId);
            else look = null;
        }

        private void OnEnable()
        {
            grab.selectEntered.AddListener(OnGripped);
            grab.selectExited.AddListener(OnLetGo);
        }

        private void OnDisable()
        {
            grab.selectEntered.RemoveListener(OnGripped);
            grab.selectExited.RemoveListener(OnLetGo);
        }

        // Before it's caught: only a free hand right at it. After: like any candy.
        private bool MayGrip(IXRInteractor by)
        {
            if (Caught) return true;
            if (!Open || Time.timeScale <= 0f || by is not XRBaseInputInteractor hand || hand.hasSelection) return false;
            if (GentleFarGrab.HandDistance(hand.transform, grab) > settings.handReach) return false;
            // (A hand has more than one grabber: the whole hand has to be empty.)
            var fist = hand.GetComponentInParent<Fist>();
            return fist == null || !fist.IsHolding;
        }

        private void OnGripped(SelectEnterEventArgs args)
        {
            if (Caught) return;
            Caught = true;
            Open = false;
            caughtAt = Time.time;
            slot = Game.Saving.SaveManager.CurrentSlot;
            name = realName;
            // In the hand it's lit and seen like the path itself (Green Path Run blacks out the rest of the world).
            GreenPathDarkness.Keep(transform);
            var hand = args.interactorObject as XRBaseInputInteractor;
            // (The one buzz of the brief: straight to the hand, as Hit Buzz only lets damage through.)
            if (hand != null && settings.buzz > 0f) hand.SendHapticImpulse(settings.buzz, settings.buzzSeconds);
            Taken?.Invoke(hand);
        }

        // Let go: XRI gives it the body it had when it was gripped (asleep) and its parent then; it gets a candy's own.
        private void OnLetGo(SelectExitEventArgs args)
        {
            if (grab.isSelected) return;
            WakeUp();
            body.isKinematic = false;
            var holder = Game.Gates.GateExit.Global(Holder);
            if (gameObject.activeInHierarchy) transform.SetParent(holder != null ? holder.transform : null, true);
        }

        // It bumps, breaks and can be eaten again, as any candy.
        private void WakeUp()
        {
            if (awake) return;
            awake = true;
            body.excludeLayers = bumpsWas;
            foreach (var fsm in asleep)
                if (fsm != null) fsm.enabled = true;
            asleep.Clear();
        }

        private void Update()
        {
            if (!Caught) return;
            if (!awake && Time.time - caughtAt >= settings.eatAfter) WakeUp();
            if (Game.Saving.SaveManager.CurrentSlot != slot) Destroy(gameObject);
        }

        private void LateUpdate()
        {
            if (look == null) return;
            // Lit like the fish beside the path, so its colours are read in time; its own look again once the path is over.
            float dark = GreenPathDarkness.Darkness;
            bool path = !Caught || dark > 0.01f;
            lit = path ? 1f : Mathf.MoveTowards(lit, 0f, Time.deltaTime * 2f);
            if (lit <= 0f)
            {
                if (glowing) look.SetPropertyBlock(null);
                glowing = false;
                return;
            }
            glowing = true;
            if (block == null) block = new MaterialPropertyBlock();
            block.SetColor(EmissionId, Color.Lerp(ownGlow, Color.white * Mathf.Lerp(settings.glowInTheLight, settings.glowInTheDark, dark), lit));
            look.SetPropertyBlock(block);
        }
    }
}
