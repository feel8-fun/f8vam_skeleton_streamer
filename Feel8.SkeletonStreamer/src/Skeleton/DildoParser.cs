using SkeletonStreamer.Utils;
using System.Collections.Generic;
using UnityEngine;

namespace SkeletonStreamer.Skeleton
{
    public class DildoSkeletonParser : SkeletonParserBase
    {
        private readonly CapsuleCollider _baseCollider;
        private readonly CapsuleCollider _midCollider;
        private readonly CapsuleCollider _tipCollider;
        private readonly Transform _objectTransform;

        public DildoSkeletonParser(Atom atom) : base(atom)
        {
            _baseCollider = _atom.GetComponentByName<Transform>("b1")?.GetComponentByName<CapsuleCollider>("_Collider1");
            _midCollider = _atom.GetComponentByName<Transform>("b2")?.GetComponentByName<CapsuleCollider>("_Collider2");
            _tipCollider = _atom.GetComponentByName<Transform>("b3")?.GetComponentByName<CapsuleCollider>("_Collider2");
            _objectTransform = _atom.GetComponentByName<Transform>("object");
        }

        public override SkeletonData GetSkeletonData()
        {
            var bones = new List<BoneData>(4);

            TryAddBone(bones, GetReferenceStartBone());
            TryAddBone(bones, GetReferenceEndBone());
            TryAddBone(bones, GetPlaneStartBone());
            TryAddBone(bones, GetPlaneEndBone());

            return new SkeletonData
            {
                modelName = _atom.name,
                timestamp = GetTimestampMs(),
                schema = "VAMDildo@1.0",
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

            if (_baseCollider == null || _midCollider == null || _tipCollider == null)
                return false;

            var basePosition = _baseCollider.transform.position - _baseCollider.transform.up * (_baseCollider.radius / 2f);
            var midPosition = _midCollider.transform.position;
            var tipPosition = _tipCollider.transform.position + _tipCollider.transform.up * _tipCollider.height;
            var up = (tipPosition - midPosition).normalized;
            var right = -_baseCollider.transform.right;
            var forward = Vector3.Cross(right, up).normalized;
            var length = Vector3.Distance(basePosition, midPosition) + Vector3.Distance(midPosition, tipPosition);

            var rotation = _objectTransform != null
                ? Quaternion.LookRotation(_objectTransform.forward, up)
                : Quaternion.LookRotation(forward, up);
            var planeNormal = _objectTransform != null ? _objectTransform.forward.normalized : forward;
            var planeTangent = _objectTransform != null ? _objectTransform.right.normalized : right.normalized;

            pose = new ReferencePose
            {
                Start = basePosition,
                End = basePosition + up * length,
                Rotation = rotation,
                PlaneEnd = basePosition + planeTangent,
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
