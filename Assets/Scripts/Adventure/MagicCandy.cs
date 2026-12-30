using Game.Bonus;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Adventure
{
    /// <summary>
    /// A magic candy that lies in a room (Candy Finds): it floats and turns, tells its name and what it would do as the player
    /// comes near, and is grabbed and eaten like any other candy. Nothing takes it by itself, not the magnet either.
    /// </summary>
    public class MagicCandy : MonoBehaviour
    {
        private const float Size = 0.17f, MouthReach = 0.17f, TellWithin = 2.6f;

        public string Id { get; private set; }

        private XRGrabInteractable grab;
        private Rigidbody body;
        private TextMeshPro words;
        private Vector3 home;
        private bool loose, taken;

        public bool IsHeld => grab != null && grab.isSelected;

        public static MagicCandy Make(AdventureSettings.Power power, Vector3 at, AdventureSettings.Finds set)
        {
            var go = new GameObject("Magic Candy " + power.id);
            go.SetActive(false);
            go.transform.position = at;
            var look = ModelLook.Make(power.model, go.transform, Size);
            if (look != null)
            {
                look.Turn = 70f;
                look.Glow(0.3f);
            }
            go.AddComponent<SphereCollider>().radius = 0.1f;
            var body = go.AddComponent<Rigidbody>();
            body.mass = 0.3f;
            body.isKinematic = true;
            var grab = go.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
            grab.useDynamicAttach = true;
            grab.farAttachMode = UnityEngine.XR.Interaction.Toolkit.Attachment.InteractableFarAttachMode.Near;
            var made = go.AddComponent<MagicCandy>();
            made.Id = power.id;
            made.grab = grab;
            made.body = body;
            made.home = at;
            made.words = made.Tell(power);
            go.SetActive(true);
            var fx = AdventureSettings.I.powers;
            if (fx.taken != null) EffectPool.Play(fx.taken, at, 0.4f);
            TrialSound.Play(fx.bubbleSound, at, 0.6f, 1.3f);
            return made;
        }

        private TextMeshPro Tell(AdventureSettings.Power power)
        {
            var go = new GameObject("Words");
            go.transform.SetParent(transform, false);
            var tmp = go.AddComponent<TextMeshPro>();
            var (title, line) = CandyChoice.Words(power);
            tmp.text = $"<b>{Game.Themes.ThemeWords.Text(title)}</b>\n<size=80%>{Game.Themes.ThemeWords.Text(line)}</size>";
            tmp.fontSize = 0.75f;
            tmp.alignment = TextAlignmentOptions.Bottom;
            tmp.rectTransform.sizeDelta = new Vector2(0.85f, 0.3f);
            tmp.enabled = false;
            return tmp;
        }

        private void Update()
        {
            if (taken || Camera.main == null) return;
            var eyes = Camera.main.transform;
            if (IsHeld) loose = true;
            if (!loose) transform.position = home + Vector3.up * (Mathf.Sin(Time.time * 2f) * 0.03f);
            else if (!IsHeld && body.isKinematic)
            {
                // Let go: it falls like any candy.
                body.isKinematic = false;
                body.useGravity = true;
            }
            var mouth = eyes.position + eyes.forward * 0.06f + Vector3.down * 0.07f;
            if (IsHeld && (transform.position - mouth).sqrMagnitude < MouthReach * MouthReach) { Eat(); return; }
            // (Fallen out of the room: back where it was.)
            if (loose && !IsHeld && transform.position.y < home.y - 3f)
            {
                body.isKinematic = true;
                transform.position = home;
                loose = false;
            }
            var to = eyes.position - transform.position;
            words.enabled = to.sqrMagnitude < TellWithin * TellWithin;
            if (!words.enabled) return;
            words.transform.position = transform.position + Vector3.up * 0.3f;
            words.transform.rotation = Quaternion.LookRotation(-to, Vector3.up);
        }

        /// <summary>Eaten: the run has it, or a rank more of it.</summary>
        public void Eat()
        {
            if (taken) return;
            string id = RunPowers.CanTake(Id) ? Id : CandyFinds.Which("which");
            if (id != null && !RunPowers.Give(id)) return;
            taken = true;
            AdventureRun.SetLying("");
            AdventureRun.SaveNow();
            if (id != null)
            {
                TrialSound.Play(AdventureSettings.I.powers.takenSound, transform.position, 0.8f);
                RunPowers.ShowOnHands(id);
            }
            if (IsHeld && grab.interactionManager != null) grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)grab);
            Destroy(gameObject);
        }
    }
}
