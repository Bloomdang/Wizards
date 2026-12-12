using UnityEngine;

namespace Wizards
{
    /// <summary>Hoạt ảnh tạm bằng code. Thay bằng Animator khi có model thật.</summary>
    public class PlayerView : MonoBehaviour
    {
        [SerializeField] Transform body;
        [SerializeField] Transform leftLeg;
        [SerializeField] Transform rightLeg;
        [SerializeField] GameObject idleStaff;
        [SerializeField] Transform swingPivot;
        [SerializeField] Transform model;
        [SerializeField] HitFlash flash;
        [SerializeField] float swingTime = 0.22f;
        [SerializeField] float swingAngle = 86f;

        float walkPhase;
        float swingTimer;
        float swingSide = 1f;

        public bool Moving { get; set; }
        /// <summary>Chỉ xoay model, không xoay Rigidbody.</summary>
        public Quaternion Facing { get => model.rotation; set => model.rotation = value; }
        public bool Swinging => swingTimer > 0f;

        public void PlaySwing()
        {
            swingTimer = swingTime;
            swingSide = -swingSide;
        }

        public void PlayHit()
        {
            if (flash) flash.Play(0.15f);
        }

        void Update()
        {
            if (Moving) walkPhase += Time.deltaTime * 11f;
            float stride = Moving ? Mathf.Sin(walkPhase) * 32f : 0f;
            leftLeg.localRotation = Quaternion.Euler(stride, 0f, 0f);
            rightLeg.localRotation = Quaternion.Euler(-stride, 0f, 0f);
            float bob = Moving ? Mathf.Abs(Mathf.Cos(walkPhase)) * 0.07f : Mathf.Sin(Time.time * 2.2f) * 0.025f;
            body.localPosition = new Vector3(0f, bob, 0f);

            swingTimer -= Time.deltaTime;
            bool swinging = Swinging;
            if (idleStaff.activeSelf == swinging) idleStaff.SetActive(!swinging);
            if (swingPivot.gameObject.activeSelf != swinging) swingPivot.gameObject.SetActive(swinging);
            if (!swinging) return;
            float t = Mathf.SmoothStep(0f, 1f, 1f - swingTimer / swingTime);
            swingPivot.localRotation = Quaternion.Euler(0f, Mathf.Lerp(-swingAngle, swingAngle, t) * swingSide, 0f);
        }
    }
}
