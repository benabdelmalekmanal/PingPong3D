using UnityEngine;

[DefaultExecutionOrder(-1000)]
[DisallowMultipleComponent]
[RequireComponent(typeof(Animator))]
public sealed class SofaSpectator : MonoBehaviour
{
    [SerializeField] private Transform televisionScreen;
    [SerializeField] private float phase;

    [SerializeField, HideInInspector] private Quaternion[] rigRestRotations;

    private static readonly HumanBodyBones[] PosedBones =
    {
        HumanBodyBones.Head,
        HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm,
        HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm,
        HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot,
        HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot
    };

    private Transform head;
    private Quaternion headRest;
    private float startedAt;
    private Chain leftArm, rightArm, leftLeg, rightLeg;

    private void Awake()
    {
        if (!(InspectorReferences.Require(this, televisionScreen, nameof(televisionScreen))))
        {
            enabled = false;
            return;
        }

        Animator rig = GetComponent<Animator>();
        // Disable animation writes before restoring the reference used by the procedural pose.
        rig.enabled = false;
        if (rigRestRotations != null && rigRestRotations.Length == PosedBones.Length)
        {
            for (int i = 0; i < PosedBones.Length; i++)
                rig.GetBoneTransform(PosedBones[i]).localRotation = rigRestRotations[i];
        }

        head = rig.GetBoneTransform(HumanBodyBones.Head);
        headRest = head.localRotation;
        leftArm = new Chain(rig, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand);
        rightArm = new Chain(rig, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
        leftLeg = new Chain(rig, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes);
        rightLeg = new Chain(rig, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightToes);
        startedAt = Time.unscaledTime;
        Pose(0f);
    }

    private void LateUpdate() => Pose(Time.unscaledTime - startedAt);

    private void Pose(float time)
    {
        Vector3 forward = transform.forward;
        Vector3 up = transform.up;
        Vector3 right = transform.right;
        // A brief lean and hand lift occasionally, independent of either match.
        float cycle = Mathf.Repeat(time, 17f + phase);
        float reaction = Mathf.Sin(Mathf.Clamp01((cycle - 8f - phase) / 1.8f) * Mathf.PI);
        leftLeg.Aim(forward - up * .30f - right * .15f, -up + forward * .05f);
        rightLeg.Aim(forward - up * .30f + right * .15f, -up + forward * .05f);
        leftLeg.LevelFoot(forward - right * .12f, up);
        rightLeg.LevelFoot(forward + right * .12f, up);
        Vector3 leftWrist = leftLeg.ThighPoint(.54f) + up * .065f;
        Vector3 rightWrist = rightLeg.ThighPoint(.54f) + up * (.065f + reaction * .075f);
        leftArm.Reach(leftWrist, -forward - right * .5f);
        rightArm.Reach(rightWrist, -forward + right * .5f);

        head.localRotation = headRest;
        if (!televisionScreen)
            return;

        Vector3 look = transform.InverseTransformDirection(televisionScreen.position - head.position).normalized;
        float yaw = Mathf.Clamp(Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg, -30f, 30f);
        float pitch = Mathf.Clamp(Mathf.Asin(look.y) * Mathf.Rad2Deg, -18f, 18f);
        head.rotation = Quaternion.AngleAxis(yaw + Mathf.Sin(time * .63f + phase) * 2f, up)
            * Quaternion.AngleAxis(-pitch - reaction * 2.5f, right) * head.rotation;
    }

    private sealed class Chain
    {
        private readonly Transform upper, lower, tip, toes;
        private readonly Quaternion initialUpper, initialLower, initialTip;

        public Chain(Animator rig, HumanBodyBones a, HumanBodyBones b, HumanBodyBones c, HumanBodyBones? toeBone = null)
        {
            upper = rig.GetBoneTransform(a);
            lower = rig.GetBoneTransform(b);
            tip = rig.GetBoneTransform(c);
            toes = toeBone.HasValue ? rig.GetBoneTransform(toeBone.Value) : null;
            initialUpper = upper.localRotation;
            initialLower = lower.localRotation;
            initialTip = tip.localRotation;
        }

        public void Aim(Vector3 upperDirection, Vector3 lowerDirection)
        {
            upper.localRotation = initialUpper;
            lower.localRotation = initialLower;
            upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, upperDirection) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(tip.position - lower.position, lowerDirection) * lower.rotation;
        }

        public Vector3 ThighPoint(float fraction) => Vector3.Lerp(upper.position, lower.position, fraction);

        public void Reach(Vector3 target, Vector3 elbowHint)
        {
            upper.localRotation = initialUpper;
            lower.localRotation = initialLower;
            float upperLength = Vector3.Distance(upper.position, lower.position);
            float lowerLength = Vector3.Distance(lower.position, tip.position);
            Vector3 offset = target - upper.position;
            Vector3 direction = offset.normalized;
            float reach = Mathf.Clamp(offset.magnitude, Mathf.Abs(upperLength - lowerLength) + .001f, upperLength + lowerLength - .001f);
            float along = (upperLength * upperLength - lowerLength * lowerLength + reach * reach) / (2f * reach);
            float bend = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));
            Vector3 elbow = upper.position + direction * along + Vector3.ProjectOnPlane(elbowHint, direction).normalized * bend;
            Aim(elbow - upper.position, upper.position + direction * reach - elbow);
        }

        public void LevelFoot(Vector3 forward, Vector3 up)
        {
            if (!toes)
                return;

            tip.localRotation = initialTip;
            tip.rotation = Quaternion.FromToRotation(toes.position - tip.position, forward - up * .22f) * tip.rotation;
        }
    }
}
