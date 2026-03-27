using SkeletonStreamer.Utils;
using System.Collections.Generic;
using UnityEngine;

namespace SkeletonStreamer.Skeleton
{
    public class MaleSkeletonParser : SkeletonParserBase
    {
        private readonly Transform _anusLeft;
        private readonly Transform _anusRight;
        private readonly Transform _topLip;
        private readonly Transform _bottomLip;
        private readonly Transform _mouthTrigger;
        private readonly Transform _fingerBaseLeft;
        private readonly Transform _fingerBaseRight;
        private readonly Transform _fingerTipLeft;
        private readonly Transform _fingerTipRight;
        private readonly Transform _leftFootBase;
        private readonly Transform _rightFootBase;
        private readonly CapsuleCollider _gen1Collider;
        private readonly CapsuleCollider _gen2Collider;
        private readonly CapsuleCollider _gen3aCollider;
        private readonly CapsuleCollider _gen3bCollider;

        public MaleSkeletonParser(Atom atom) : base(atom)
        {
            _anusLeft = _atom.GetComponentByName<CapsuleCollider>("_JointAlMale")?.transform
                ?? _atom.GetComponentByName<CapsuleCollider>("_JointAl")?.transform;
            _anusRight = _atom.GetComponentByName<CapsuleCollider>("_JointArMale")?.transform
                ?? _atom.GetComponentByName<CapsuleCollider>("_JointAr")?.transform;

            _bottomLip = _atom
                .GetComponentByName<Transform>("lowerJawStandardColliders")
                ?.GetComponentByName<CapsuleCollider>("_ColliderLipM")
                ?.transform;
            _topLip = _atom
                .GetComponentByName<Transform>("AutoCollidersTongueUpperLip")
                ?.GetComponentByName<Transform>("AutoColliderAutoCollidersFaceCentral2Hard");
            _mouthTrigger = _atom.GetRigidBodyByName("MouthTrigger")?.transform;

            var leftCarpal = _atom.GetRigidBodyByName("lCarpal2");
            var rightCarpal = _atom.GetRigidBodyByName("rCarpal2");
            _fingerBaseLeft = leftCarpal?.GetComponentByName<CapsuleCollider>("_Collider3")?.transform;
            _fingerBaseRight = rightCarpal?.GetComponentByName<CapsuleCollider>("_Collider3")?.transform;
            _fingerTipLeft = _atom.GetRigidBodyByName("lPinky3")?.GetComponentInChildren<CapsuleCollider>()?.transform;
            _fingerTipRight = _atom.GetRigidBodyByName("rPinky3")?.GetComponentInChildren<CapsuleCollider>()?.transform;

            _leftFootBase = _atom.GetRigidBodyByName("lFoot")?.GetComponentByName<CapsuleCollider>("_Collider6")?.transform;
            _rightFootBase = _atom.GetRigidBodyByName("rFoot")?.GetComponentByName<CapsuleCollider>("_Collider6")?.transform;

            _gen1Collider = _atom.GetComponentByName<CapsuleCollider>("AutoColliderGen1Hard");
            _gen2Collider = _atom.GetComponentByName<CapsuleCollider>("AutoColliderGen2Hard");
            _gen3aCollider = _atom.GetComponentByName<CapsuleCollider>("AutoColliderGen3aHard");
            _gen3bCollider = _atom.GetComponentByName<CapsuleCollider>("AutoColliderGen3bHard");
        }

        public override SkeletonData GetSkeletonData()
        {
            var bones = new List<BoneData>(11);

            TryAddBone(bones, GetAnusBone());
            TryAddBone(bones, GetMouthBone());
            TryAddBone(bones, GetLeftHandBone());
            TryAddBone(bones, GetRightHandBone());
            TryAddBone(bones, GetLeftFootBone());
            TryAddBone(bones, GetRightFootBone());
            TryAddBone(bones, GetFeetBone());
            TryAddBone(bones, GetReferenceStartBone());
            TryAddBone(bones, GetReferenceEndBone());
            TryAddBone(bones, GetPlaneStartBone());
            TryAddBone(bones, GetPlaneEndBone());

            return new SkeletonData
            {
                modelName = _atom.name,
                timestamp = GetTimestampMs(),
                schema = "VAMMale@1.0",
                bones = bones.ToArray()
            };
        }

        private static void TryAddBone(List<BoneData> bones, BoneData? bone)
        {
            if (bone.HasValue)
                bones.Add(bone.Value);
        }

        private static BoneData CreateBone(string name, Vector3 position, Quaternion rotation)
        {
            return new BoneData
            {
                name = name,
                x = position.x,
                y = position.y,
                z = position.z,
                qx = rotation.x,
                qy = rotation.y,
                qz = rotation.z,
                qw = rotation.w
            };
        }

        private BoneData? GetAnusBone()
        {
            if (_anusLeft == null || _anusRight == null)
                return null;

            var rotation = Quaternion.LookRotation(
                ((_anusLeft.forward + _anusRight.forward) * 0.5f).normalized,
                ((_anusLeft.up + _anusRight.up) * 0.5f).normalized);

            return CreateBone("Anus", (_anusLeft.position + _anusRight.position) * 0.5f, rotation);
        }

        private BoneData? GetMouthBone()
        {
            if (_topLip == null || _bottomLip == null || _mouthTrigger == null)
                return null;

            var center = (_topLip.position + _bottomLip.position) * 0.5f;
            var up = (_mouthTrigger.position - center).normalized;
            var right = -_mouthTrigger.right;
            var forward = Vector3.Cross(right, up).normalized;
            var position = center - up * Vector3.Distance(center, _mouthTrigger.position) * 0.2f;

            return CreateBone("Mouth", position, Quaternion.LookRotation(forward, up));
        }

        private BoneData? GetLeftHandBone()
        {
            return GetHandBone("LeftHand", _fingerBaseLeft, _fingerTipLeft, true);
        }

        private BoneData? GetRightHandBone()
        {
            return GetHandBone("RightHand", _fingerBaseRight, _fingerTipRight, false);
        }

        private static BoneData? GetHandBone(string name, Transform fingerBase, Transform fingerTip, bool isLeft)
        {
            if (fingerBase == null || fingerTip == null)
                return null;

            var baseCollider = fingerBase.GetComponent<CapsuleCollider>();
            var tipCollider = fingerTip.GetComponent<CapsuleCollider>();
            var basePosition = baseCollider == null
                ? fingerBase.position
                : baseCollider.transform.position
                    - baseCollider.transform.right * (baseCollider.height / 2f - baseCollider.radius)
                    - baseCollider.transform.up * baseCollider.radius;
            var tipPosition = tipCollider == null
                ? fingerTip.position
                : tipCollider.transform.position
                    - tipCollider.transform.right * (tipCollider.height / 2f - tipCollider.radius)
                    - tipCollider.transform.up * tipCollider.radius;
            var position = (basePosition + tipPosition) * 0.5f;
            var up = fingerBase.forward;
            var right = isLeft ? -fingerBase.up : fingerBase.up;
            var forward = isLeft ? -fingerBase.right : fingerBase.right;

            return CreateBone(name, position, Quaternion.LookRotation(forward, up));
        }

        private BoneData? GetLeftFootBone()
        {
            return GetFootBone("LeftFoot", _leftFootBase, true);
        }

        private BoneData? GetRightFootBone()
        {
            return GetFootBone("RightFoot", _rightFootBase, false);
        }

        private static BoneData? GetFootBone(string name, Transform footBase, bool isLeft)
        {
            if (footBase == null)
                return null;

            var collider = footBase.GetComponent<CapsuleCollider>();
            var up = isLeft ? footBase.right : -footBase.right;
            var right = isLeft ? -footBase.forward : footBase.forward;
            var forward = -footBase.up;
            var position = footBase.position + forward * (collider != null ? collider.radius : 0f);

            return CreateBone(name, position, Quaternion.LookRotation(forward, up));
        }

        private BoneData? GetFeetBone()
        {
            if (_leftFootBase == null || _rightFootBase == null)
                return null;

            var leftCollider = _leftFootBase.GetComponent<CapsuleCollider>();
            var rightCollider = _rightFootBase.GetComponent<CapsuleCollider>();
            var leftPosition = _leftFootBase.position - _leftFootBase.up * (leftCollider != null ? leftCollider.radius : 0f);
            var rightPosition = _rightFootBase.position - _rightFootBase.up * (rightCollider != null ? rightCollider.radius : 0f);
            var forward = ((_leftFootBase.forward + _rightFootBase.forward) * 0.5f).normalized;
            var up = Vector3.Cross((leftPosition - rightPosition).normalized, forward).normalized;

            return CreateBone("Feet", (leftPosition + rightPosition) * 0.5f, Quaternion.LookRotation(forward, up));
        }

        private BoneData? GetReferenceStartBone()
        {
            ReferencePose pose;
            if (!TryGetReferencePose(out pose))
                return null;

            return CreateBone("ReferenceStart", pose.Start, pose.Rotation);
        }

        private BoneData? GetReferenceEndBone()
        {
            ReferencePose pose;
            if (!TryGetReferencePose(out pose))
                return null;

            return CreateBone("ReferenceEnd", pose.End, pose.Rotation);
        }

        private BoneData? GetPlaneStartBone()
        {
            ReferencePose pose;
            if (!TryGetReferencePose(out pose))
                return null;

            return CreateBone("PlaneStart", pose.Start, pose.PlaneRotation);
        }

        private BoneData? GetPlaneEndBone()
        {
            ReferencePose pose;
            if (!TryGetReferencePose(out pose))
                return null;

            return CreateBone("PlaneEnd", pose.PlaneEnd, pose.PlaneRotation);
        }

        private bool TryGetReferencePose(out ReferencePose pose)
        {
            pose = default(ReferencePose);

            if (_gen1Collider == null || _gen2Collider == null || _gen3aCollider == null || _gen3bCollider == null)
                return false;

            var gen1Transform = _gen1Collider.transform;
            var start = gen1Transform.position - gen1Transform.up * (_gen1Collider.height / 2f - _gen1Collider.radius);
            var gen2Position = _gen2Collider.transform.position;
            var gen3aPosition = _gen3aCollider.transform.position;
            var end = _gen3bCollider.transform.position + _gen3bCollider.transform.right * _gen3bCollider.radius;
            var up = gen1Transform.up;
            var right = -gen1Transform.forward;
            var forward = Vector3.Cross(right, up).normalized;

            var length = Vector3.Distance(start, gen2Position)
                + Vector3.Distance(gen2Position, gen3aPosition)
                + Vector3.Distance(gen3aPosition, end);
            var normalizedUp = up.normalized;
            var planeNormal = normalizedUp;
            var planeTangent = right.normalized;

            var pelvisRight = _atom.GetComponentByName<Collider>("AutoColliderpelvisFR3Joint")?.transform;
            var pelvisLeft = _atom.GetComponentByName<Collider>("AutoColliderpelvisFL3Joint")?.transform;
            var pelvisMid = _atom.GetComponentByName<Transform>("AutoColliderpelvisF1")
                ?.GetComponentByName<Collider>("AutoColliderpelvisF4Joint")
                ?.transform;

            if (pelvisRight != null && pelvisLeft != null && pelvisMid != null)
            {
                planeNormal = -Vector3.Cross(
                    pelvisMid.position - pelvisLeft.position,
                    pelvisMid.position - pelvisRight.position).normalized;
                planeTangent = Vector3.Cross(
                    planeNormal,
                    pelvisMid.position - (pelvisLeft.position + pelvisRight.position) * 0.5f).normalized;
            }

            pose = new ReferencePose
            {
                Start = start,
                End = start + normalizedUp * length,
                Rotation = Quaternion.LookRotation(forward, normalizedUp),
                PlaneEnd = start + planeTangent,
                PlaneRotation = Quaternion.LookRotation(Vector3.Cross(planeNormal, planeTangent).normalized, planeNormal)
            };
            return true;
        }

        private struct ReferencePose
        {
            public Vector3 Start;
            public Vector3 End;
            public Vector3 PlaneEnd;
            public Quaternion Rotation;
            public Quaternion PlaneRotation;
        }
    }
}
