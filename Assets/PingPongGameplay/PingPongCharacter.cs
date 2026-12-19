using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Animator))]
public sealed class PingPongCharacter : MonoBehaviour
{
    [SerializeField] private PlayerPaddle paddle;
    [SerializeField] private Vector3 gripOffset = new Vector3(0f, -0.087f, 0f);

    // The scene displays the ready pose. The solver calibrates against the imported rig.
    [SerializeField, HideInInspector] private BindBone[] bindPose = System.Array.Empty<BindBone>();

    [System.Serializable]
    private struct BindBone
    {
        public Transform bone;
        public Vector3 localPosition;
        public Quaternion localRotation;
    }

    private Transform hips, spine, chest, hand;
    private Vector3 restHips, previousLane, rootOffset, palmCenter;
    private Quaternion restSpine, restChest, handBasis;
    private Quaternion freeHandBasis, freeHandRest;
    private Vector3 freePalmCenter, freePalmNormal;
    private bool holdingBall;
    private float holdBlend;
    private Limb rightArm, leftArm, leftLeg, rightLeg;
    private Foot leftFoot, rightFoot, steppingFoot;
    private Quaternion leftFootRotation, rightFootRotation;
    private float sideways;
    private float lateralReach;

    internal PlayerPaddle Paddle => paddle;

    internal void SetHoldingBall(bool holding) => holdingBall = holding;

    internal void SnapToReady()
    {
        previousLane = paddle.VisualLanePosition;
        transform.position = previousLane + rootOffset;
        sideways = lateralReach = 0f;
        steppingFoot = null;
        leftFoot.Reset(transform);
        rightFoot.Reset(transform);
        UpdatePose(0f);
    }

    internal Vector3 FreeHandBallPosition(float radius)
    {
        Transform freeHand = leftArm.End;
        return freeHand.position + freeHand.rotation * (freePalmCenter + freePalmNormal * (radius + 0.008f));
    }

    private void Awake()
    {
        if (!(InspectorReferences.Require(this, paddle, nameof(paddle))))
        {
            enabled = false;
            return;
        }

        var rig = GetComponent<Animator>();
        rig.applyRootMotion = false;
        if (!paddle || !rig.avatar || !rig.avatar.isValid || !rig.isHuman)
        {
            Debug.LogError("PingPongCharacter requires a valid humanoid and a paddle.", this);
            enabled = false;
            return;
        }

        foreach (var reference in bindPose)
        {
            if (reference.bone)
                reference.bone.SetLocalPositionAndRotation(reference.localPosition, reference.localRotation);
        }

        hips = rig.GetBoneTransform(HumanBodyBones.Hips);
        spine = rig.GetBoneTransform(HumanBodyBones.Spine);
        chest = rig.GetBoneTransform(HumanBodyBones.Chest);
        hand = rig.GetBoneTransform(HumanBodyBones.RightHand);
        rightArm = new Limb(rig, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
        leftArm = new Limb(rig, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand);
        Transform freeHand = leftArm.End;
        freeHandRest = freeHand.localRotation;
        Vector3 freeFingers = rig.GetBoneTransform(HumanBodyBones.LeftMiddleProximal).position - freeHand.position;
        Vector3 freeKnuckles = rig.GetBoneTransform(HumanBodyBones.LeftIndexProximal).position
            - rig.GetBoneTransform(HumanBodyBones.LeftLittleProximal).position;
        Vector3 freeNormal = Vector3.Cross(freeKnuckles, freeFingers).normalized;
        Quaternion inverseFreeHand = Quaternion.Inverse(freeHand.rotation);
        freeHandBasis = inverseFreeHand * Quaternion.LookRotation(freeFingers, freeNormal);
        freePalmCenter = inverseFreeHand * (freeFingers * 0.65f);
        freePalmNormal = inverseFreeHand * freeNormal;
        leftLeg = new Limb(rig, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot);
        rightLeg = new Limb(rig, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot);
        restHips = hips.localPosition;
        restSpine = spine.localRotation;
        restChest = chest ? chest.localRotation : Quaternion.identity;
        leftFoot = new Foot(transform, leftLeg.End, -1f);
        rightFoot = new Foot(transform, rightLeg.End, 1f);
        leftFootRotation = Quaternion.Inverse(transform.rotation) * leftLeg.End.rotation;
        rightFootRotation = Quaternion.Inverse(transform.rotation) * rightLeg.End.rotation;
        Vector3 fingers = rig.GetBoneTransform(HumanBodyBones.RightMiddleProximal).position - hand.position;
        Vector3 knuckles = rig.GetBoneTransform(HumanBodyBones.RightIndexProximal).position
            - rig.GetBoneTransform(HumanBodyBones.RightLittleProximal).position;
        handBasis = Quaternion.Inverse(hand.rotation) * Quaternion.LookRotation(fingers, knuckles);
        Vector3 palmNormal = Vector3.Cross(fingers, knuckles).normalized;
        Vector3 gripCenter = fingers * 0.62f + palmNormal * 0.015f;
        palmCenter = Quaternion.Inverse(hand.rotation) * gripCenter;
        CurlGrip(rig, knuckles.normalized, hand.position + gripCenter);
        previousLane = paddle.transform.position;
        rootOffset = transform.position - previousLane;
    }

    private Vector3 Grip => paddle.transform.TransformPoint(gripOffset);
    private void Start() => UpdatePose(0f);

    private void LateUpdate() => UpdatePose(Time.deltaTime);

    private void UpdatePose(float dt)
    {
        Vector3 grip = Grip;
        Vector3 lane = Application.isPlaying ? paddle.VisualLanePosition : paddle.transform.position;
        float speed = dt > 0f ? Vector3.Dot(lane - previousLane, transform.right) / dt : 0f;
        previousLane = lane;
        sideways = Mathf.Lerp(sideways, Mathf.Clamp(speed / 2.25f, -1f, 1f), 1f - Mathf.Exp(-14f * dt));
        lateralReach = Mathf.Lerp(lateralReach, sideways * 0.085f, 1f - Mathf.Exp(-14f * dt));
        transform.position = lane + rootOffset - transform.right * lateralReach;

        float strokeSide = paddle.StrokeSide;
        float windup = paddle.Windup;
        float stroke = paddle.FollowThrough;
        float finish = paddle.Finish;
        float smash = paddle.IsSmash ? stroke : 0f;
        float torsoTurn = stroke + 0.32f * finish - 0.83f * windup;
        float backhand = strokeSide < 0f ? stroke : 0f;
        Vector3 hipOffset = transform.right * (sideways * 0.025f - strokeSide * stroke * 0.025f)
            + transform.forward * (0.04f * backhand + 0.042f * finish - 0.033f * windup)
            - transform.up * (0.09f + 0.008f * Mathf.Sin((Application.isPlaying ? Time.time : 0f) * 5f) + 0.018f * stroke
                + 0.030f * windup + 0.025f * backhand + 0.024f * finish - 0.052f * smash);
        hips.localPosition = restHips + hips.parent.InverseTransformVector(hipOffset);
        AimTorso(spine, restSpine, 12f + stroke * 8f + finish * 5f - smash * 12f, -strokeSide * torsoTurn * (strokeSide < 0f ? 29f : 42f), -sideways * 8f);
        if (chest)
            AimTorso(chest, restChest, -8f * smash, -strokeSide * torsoTurn * (strokeSide < 0f ? 8f : 16f), 0f);

        Vector3 up = paddle.transform.up;
        // The handle follows the paddle; rotate the wrist with the blade without driving its body.
        Vector3 palm = Vector3.Slerp(transform.forward, paddle.transform.forward, 0.56f);
        palm = Vector3.ProjectOnPlane(palm, up).normalized;
        Quaternion wrist = Quaternion.LookRotation(palm, up) * Quaternion.Inverse(handBasis);
        Vector3 wristTarget = grip - wrist * palmCenter;
        Vector3 elbow = transform.right * (0.8f + 0.52f * windup - strokeSide * stroke * 0.55f)
            + transform.up * (-0.85f + stroke * 0.50f + smash * 0.32f + finish * 0.15f)
            - transform.forward * (0.30f + 0.75f * windup);
        Vector3 reach = wristTarget - rightArm.Origin;
        float overreach = Mathf.Max(0f, reach.magnitude - rightArm.Reach + 0.012f);
        hips.localPosition += hips.parent.InverseTransformVector(reach.normalized * overreach);

        PlantFeet(dt, speed);
        rightArm.Solve(wristTarget, elbow);
        hand.rotation = wrist;
        holdBlend = Mathf.MoveTowards(holdBlend, holdingBall ? 1f : 0f, dt * 6f);
        Vector3 readyHand = hips.position - transform.right * (0.30f + 0.07f * stroke)
            + transform.forward * 0.29f + transform.up * 0.13f;
        Vector3 serveHand = hips.position - transform.right * 0.22f
            + transform.forward * 0.28f + transform.up * 0.18f;
        leftArm.Solve(Vector3.Lerp(readyHand, serveHand, holdBlend), -transform.right - transform.up);
        Transform freeHand = leftArm.End;
        freeHand.localRotation = freeHandRest;
        if (holdBlend > 0f)
        {
            Quaternion palmUp = Quaternion.LookRotation(transform.forward, transform.up) * Quaternion.Inverse(freeHandBasis);
            freeHand.rotation = Quaternion.Slerp(freeHand.rotation, palmUp, holdBlend);
        }
    }

    private static void CurlGrip(Animator rig, Vector3 knuckleAxis, Vector3 gripCenter)
    {
        // The paddle handle sits across the palm, so curl each finger around the knuckle line.
        for (int index = (int)HumanBodyBones.RightIndexProximal;
            index <= (int)HumanBodyBones.RightLittleDistal; index++)
        {
            Transform joint = rig.GetBoneTransform((HumanBodyBones)index);
            if (!joint)
                continue;

            int jointIndex = (index - (int)HumanBodyBones.RightIndexProximal) % 3;
            float angle = jointIndex == 0 ? -58f : jointIndex == 1 ? -67f : -43f;
            joint.rotation = Quaternion.AngleAxis(angle, knuckleAxis) * joint.rotation;
        }
        OpposeThumb(rig, gripCenter);
    }

    private static void OpposeThumb(Animator rig, Vector3 gripCenter)
    {
        Transform baseJoint = rig.GetBoneTransform(HumanBodyBones.RightThumbProximal);
        Transform tip = rig.GetBoneTransform(HumanBodyBones.RightThumbDistal);
        if (!baseJoint || !tip)
            return;

        Quaternion towardGrip = Quaternion.FromToRotation(tip.position - baseJoint.position, gripCenter - baseJoint.position);
        baseJoint.rotation = Quaternion.RotateTowards(Quaternion.identity, towardGrip, 27f) * baseJoint.rotation;
    }

    private void AimTorso(Transform bone, Quaternion rest, float pitch, float yaw, float roll)
    {
        bone.localRotation = rest;
        bone.rotation = transform.rotation * Quaternion.Euler(pitch, yaw, roll)
            * Quaternion.Inverse(transform.rotation) * bone.rotation;
    }

    private void PlantFeet(float dt, float speed)
    {
        Vector3 lead = transform.right * (Mathf.Clamp(speed, -2.25f, 2.25f) * 0.065f);
        Vector3 leftTarget = leftFoot.Target(transform);
        Vector3 rightTarget = rightFoot.Target(transform);
        if (steppingFoot == null)
        {
            float leftError = leftFoot.DistanceFrom(leftTarget);
            float rightError = rightFoot.DistanceFrom(rightTarget);
            float threshold = Mathf.Abs(sideways) > 0.1f ? 0.072f : 0.04f;
            if (Mathf.Max(leftError, rightError) > threshold)
            {
                bool stepLeft = leftError > rightError + 0.015f
                    || (Mathf.Abs(leftError - rightError) <= 0.015f && sideways < 0f);
                steppingFoot = stepLeft ? leftFoot : rightFoot;
                Foot support = stepLeft ? rightFoot : leftFoot;
                Vector3 target = (stepLeft ? leftTarget : rightTarget) + lead;
                Vector3 outward = stepLeft ? -transform.right : transform.right;
                float separation = Vector3.Dot(target - support.Position, outward);
                target += outward * Mathf.Max(0f, 0.15f - separation);
                steppingFoot.Begin(target, Mathf.Lerp(0.18f, 0.094f, Mathf.Abs(sideways)));
            }
        }

        if (steppingFoot != null && steppingFoot.Advance(dt))
            steppingFoot = null;

        // Lower the hips enough to keep the support ankle reachable at full paddle speed.
        float drop = Mathf.Max(leftLeg.RequiredDrop(leftFoot.Position), rightLeg.RequiredDrop(rightFoot.Position));
        hips.localPosition += hips.parent.InverseTransformVector(Vector3.down * drop);

        leftLeg.Solve(leftFoot.Position, transform.forward);
        rightLeg.Solve(rightFoot.Position, transform.forward);
        leftLeg.End.rotation = transform.rotation * leftFootRotation;
        rightLeg.End.rotation = transform.rotation * rightFootRotation;
    }

    private sealed class Foot
    {
        private readonly Vector3 stance;
        private readonly float floorHeight;
        private Vector3 start, end;
        private float progress, duration;
        public Vector3 Position { get; private set; }

        public Foot(Transform root, Transform ankle, float side)
        {
            floorHeight = ankle.position.y;
            stance = root.InverseTransformPoint(ankle.position
                + root.right * (side * 0.075f) + root.forward * (side * 0.04f));
            Position = Target(root);
        }

        public void Reset(Transform root) => Position = Target(root);

        public Vector3 Target(Transform root)
        {
            Vector3 target = root.TransformPoint(stance);
            target.y = floorHeight;
            return target;
        }

        public float DistanceFrom(Vector3 target) => Vector3.Distance(Position, target);

        public void Begin(Vector3 target, float stepDuration)
        {
            start = Position;
            end = target;
            duration = stepDuration;
            progress = 0f;
        }

        public bool Advance(float dt)
        {
            progress = Mathf.Min(1f, progress + dt / duration);
            Position = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, progress))
                + Vector3.up * (0.055f * Mathf.Sin(Mathf.PI * progress));
            return progress >= 1f;
        }
    }

    private sealed class Limb
    {
        private readonly Transform upper, lower;
        private readonly Quaternion upperRest, lowerRest;
        private readonly float upperLength, lowerLength;
        public Transform End { get; }
        public Vector3 Origin => upper.position;
        public float Reach => upperLength + lowerLength;

        public Limb(Animator rig, HumanBodyBones start, HumanBodyBones middle, HumanBodyBones end)
        {
            upper = rig.GetBoneTransform(start);
            lower = rig.GetBoneTransform(middle);
            End = rig.GetBoneTransform(end);
            upperRest = upper.localRotation;
            lowerRest = lower.localRotation;
            upperLength = Vector3.Distance(upper.position, lower.position);
            lowerLength = Vector3.Distance(lower.position, End.position);
        }

        public float RequiredDrop(Vector3 target)
        {
            Vector3 offset = upper.position - target;
            float horizontalSquared = offset.x * offset.x + offset.z * offset.z;
            float usableReach = Reach - 0.012f;
            float verticalReach = Mathf.Sqrt(Mathf.Max(0f, usableReach * usableReach - horizontalSquared));
            return Mathf.Max(0f, offset.y - verticalReach);
        }

        public void Solve(Vector3 target, Vector3 bend)
        {
            upper.localRotation = upperRest;
            lower.localRotation = lowerRest;
            Vector3 reach = target - upper.position;
            Vector3 axis = reach.normalized;
            float distance = Mathf.Clamp(reach.magnitude, Mathf.Abs(upperLength - lowerLength) + 0.001f,
                upperLength + lowerLength - 0.001f);
            float along = (upperLength * upperLength - lowerLength * lowerLength + distance * distance) / (2f * distance);
            float height = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));
            Vector3 joint = upper.position + axis * along + Vector3.ProjectOnPlane(bend, axis).normalized * height;
            upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, joint - upper.position) * upper.rotation;
            Vector3 end = upper.position + axis * distance;
            lower.rotation = Quaternion.FromToRotation(End.position - lower.position, end - lower.position) * lower.rotation;
        }
    }
}
