using SkeletonStreamer.Utils;
using System.Collections.Generic;
using UnityEngine;

namespace SkeletonStreamer.Skeleton
{
    public class FemaleSkeletonParser : SkeletonParserBase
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
        private readonly Transform _labiaTrigger;
        private readonly Transform _vaginaTrigger;
        private readonly Transform _leftFootBase;
        private readonly Transform _rightFootBase;
        private readonly CapsuleCollider _leftNipple;
        private readonly CapsuleCollider _rightNipple;
        private readonly CapsuleCollider _chest;

        public FemaleSkeletonParser(Atom atom) : base(atom)
        {
            _anusLeft = _atom.GetComponentByName<CapsuleCollider>("_JointAl")?.transform;
            _anusRight = _atom.GetComponentByName<CapsuleCollider>("_JointAr")?.transform;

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

            _labiaTrigger = _atom.GetRigidBodyByName("LabiaTrigger")?.transform;
            _vaginaTrigger = _atom.GetRigidBodyByName("VaginaTrigger")?.transform;

            _leftFootBase = _atom.GetRigidBodyByName("lFoot")?.GetComponentByName<CapsuleCollider>("_Collider6")?.transform;
            _rightFootBase = _atom.GetRigidBodyByName("rFoot")?.GetComponentByName<CapsuleCollider>("_Collider6")?.transform;

            _leftNipple = _atom.GetComponentByName<AutoCollider>("AutoColliderFemaleAutoColliderslNipple1")?.jointCollider as CapsuleCollider;
            _rightNipple = _atom.GetComponentByName<AutoCollider>("AutoColliderFemaleAutoCollidersrNipple1")?.jointCollider as CapsuleCollider;
            _chest = _atom.GetComponentByName<AutoCollider>("AutoColliderFemaleAutoColliderschest2c")?.jointCollider as CapsuleCollider;
        }

        public override SkeletonData GetSkeletonData()
        {
            var bones = new List<BoneData>(10);

            TryAddBone(bones, GetAnusBone());
            TryAddBone(bones, GetMouthBone());
            TryAddBone(bones, GetLeftHandBone());
            TryAddBone(bones, GetRightHandBone());
            TryAddBone(bones, GetLeftFootBone());
            TryAddBone(bones, GetRightFootBone());
            TryAddBone(bones, GetFeetBone());
            TryAddBone(bones, GetVaginaBone());
            TryAddBone(bones, GetLeftNippleBone());
            TryAddBone(bones, GetRightNippleBone());
            TryAddBone(bones, GetChestBone());

            return new SkeletonData
            {
                modelName = _atom.name,
                timestamp = GetTimestampMs(),
                schema = "VAMFemale@1.0",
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

            var position = GetHandPosition(fingerBase, fingerTip);
            var up = fingerBase.forward;
            var right = isLeft ? -fingerBase.up : fingerBase.up;
            var forward = isLeft ? -fingerBase.right : fingerBase.right;

            return CreateBone(name, position, Quaternion.LookRotation(forward, up));
        }

        private static Vector3 GetHandPosition(Transform fingerBase, Transform fingerTip)
        {
            var baseCollider = fingerBase.GetComponent<CapsuleCollider>();
            var tipCollider = fingerTip.GetComponent<CapsuleCollider>();
            if (baseCollider == null || tipCollider == null)
                return (fingerBase.position + fingerTip.position) * 0.5f;

            var basePosition = baseCollider.transform.position
                - baseCollider.transform.right * (baseCollider.height / 2f - baseCollider.radius)
                - baseCollider.transform.up * baseCollider.radius;
            var tipPosition = tipCollider.transform.position
                - tipCollider.transform.right * (tipCollider.height / 2f - tipCollider.radius)
                - tipCollider.transform.up * tipCollider.radius;

            return (basePosition + tipPosition) * 0.5f;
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
            var rotation = Quaternion.LookRotation(forward, up);

            return CreateBone("Feet", (leftPosition + rightPosition) * 0.5f, rotation);
        }

        private BoneData? GetVaginaBone()
        {
            if (_labiaTrigger == null || _vaginaTrigger == null)
                return null;

            var up = (_vaginaTrigger.position - _labiaTrigger.position).normalized;
            var right = _vaginaTrigger.right;
            var forward = Vector3.Cross(right, up).normalized;

            return CreateBone("Vagina", _labiaTrigger.position, Quaternion.LookRotation(forward, up));
        }

        private BoneData? GetLeftNippleBone()
        {
            return GetNippleBone("LeftNipple", _leftNipple);
        }

        private BoneData? GetRightNippleBone()
        {
            return GetNippleBone("RightNipple", _rightNipple);
        }

        private static BoneData? GetNippleBone(string name, CapsuleCollider collider)
        {
            if (collider == null)
                return null;

            var position = collider.transform.position + collider.transform.forward * collider.radius;
            return CreateBone(name, position, collider.transform.rotation);
        }

        private BoneData? GetChestBone()
        {
            if (_leftNipple == null || _rightNipple == null || _chest == null)
                return null;

            var leftPosition = _leftNipple.transform.position;
            var rightPosition = _rightNipple.transform.position;
            var chestPosition = _chest.transform.position + _chest.transform.forward * _chest.radius;
            var right = (rightPosition - leftPosition).normalized;
            var forward = _chest.transform.forward;
            var up = Vector3.Cross(forward, right).normalized;
            var position = Vector3.Lerp(chestPosition, (leftPosition + rightPosition) * 0.5f, 0.3f);

            return CreateBone("Chest", position, Quaternion.LookRotation(forward, up));
        }
    }
}
