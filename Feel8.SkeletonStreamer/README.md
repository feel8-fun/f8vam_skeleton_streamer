# SkeletonStreamer

`SkeletonStreamer` is a Virt-A-Mate plugin by `Feel8` that detects supported character rigs in the current scene, extracts selected skeleton data, and streams it to external software or hardware over UDP.

This project focuses on a narrower use case than the original controller-style implementation it was derived from. Instead of generating device control signals, `SkeletonStreamer` captures key bones from detected scene actors and sends their transform data as UDP packets for downstream processing.

## Features

- Detects supported VaM atoms in the current scene
- Extracts skeleton data from supported characters and devices
- Streams bone position and rotation data over UDP
- Refreshes tracked scene objects when the scene changes
- Keeps the implementation lightweight and focused on external skeleton transport

## Use Case

`SkeletonStreamer` is intended for integrations where an external application, service, or hardware device needs access to live skeleton data from a VaM scene.

Examples:

- Motion analysis or visualization tools
- Custom robotics or mechatronics bridges
- Real-time animation retargeting pipelines
- External telemetry or interaction systems

## Project Scope

This repository contains a simplified derivative implementation tailored for UDP skeleton export. It does not aim to reproduce the full feature set of the original project.

## Data Format

Each UDP packet contains one serialized `SkeletonData` payload:

- `modelName`: the VaM atom name
- `timestamp`: Unix time in milliseconds
- `schema`: skeleton schema identifier
- `bones`: an array of named transforms

Each `BoneData` entry contains:

- `name`
- `x`, `y`, `z`
- `qw`, `qx`, `qy`, `qz`

Current schema versions:

- `VAMFemale@1.0`
- `VAMMale@1.0`
- `VAMDildo@1.0`

Current female bone names:

- `Anus`
- `Mouth`
- `LeftHand`
- `RightHand`
- `LeftFoot`
- `RightFoot`
- `Feet`
- `Vagina`
- `LeftNipple`
- `RightNipple`
- `Chest`

Current male bone names:

- `Anus`
- `Mouth`
- `LeftHand`
- `RightHand`
- `LeftFoot`
- `RightFoot`
- `Feet`
- `ReferenceStart`
- `ReferenceEnd`
- `PlaneStart`
- `PlaneEnd`

Current dildo reference bone names:

- `ReferenceStart`
- `ReferenceEnd`
- `PlaneStart`
- `PlaneEnd`

Reference encoding:

- `ReferenceStart -> ReferenceEnd` represents the reference axis and length
- `PlaneStart -> PlaneEnd` represents the reference plane tangent direction
- Both points also carry rotation, so external consumers can reconstruct orientation in more than one way

Bone availability depends on the colliders and rig elements present in the scene. If a required collider or transform is missing, that bone is skipped instead of emitting invalid data.

### Example Consumer Logic

Yes. A Python client is a straightforward way to consume the UDP stream and reconstruct the reference axis and plane:

```python
import numpy as np


def reconstruct_reference(bones):
    reference_start = bones["ReferenceStart"]
    reference_end = bones["ReferenceEnd"]
    plane_start = bones["PlaneStart"]
    plane_end = bones["PlaneEnd"]

    start = np.array([reference_start["x"], reference_start["y"], reference_start["z"]], dtype=np.float32)
    end = np.array([reference_end["x"], reference_end["y"], reference_end["z"]], dtype=np.float32)
    plane_origin = np.array([plane_start["x"], plane_start["y"], plane_start["z"]], dtype=np.float32)
    plane_target = np.array([plane_end["x"], plane_end["y"], plane_end["z"]], dtype=np.float32)

    axis = end - start
    axis_length = np.linalg.norm(axis)
    axis_dir = axis / axis_length if axis_length > 1e-8 else np.zeros(3, dtype=np.float32)

    plane_tangent = plane_target - plane_origin
    plane_tangent_length = np.linalg.norm(plane_tangent)
    plane_tangent = (
        plane_tangent / plane_tangent_length
        if plane_tangent_length > 1e-8
        else np.zeros(3, dtype=np.float32)
    )

    plane_normal = np.cross(axis_dir, plane_tangent)
    plane_normal_length = np.linalg.norm(plane_normal)
    plane_normal = (
        plane_normal / plane_normal_length
        if plane_normal_length > 1e-8
        else np.zeros(3, dtype=np.float32)
    )

    return {
        "start": start,
        "end": end,
        "axis_dir": axis_dir,
        "axis_length": axis_length,
        "plane_tangent": plane_tangent,
        "plane_normal": plane_normal,
    }
```

Expected usage:

- Build a dictionary from `bone.name -> bone`
- Read `ReferenceStart` and `ReferenceEnd` to recover the main axis and length
- Read `PlaneStart` and `PlaneEnd` to recover the plane tangent
- Use cross products to rebuild a complete orthogonal basis if needed

If your integration already trusts quaternion orientation, you can also use the rotations carried by these bones directly and treat the point pairs as explicit geometric validation.

## Acknowledgement

This project builds on ideas and source material from [`Yoooi0/ToySerialController`](https://github.com/Yoooi0/ToySerialController).

Many thanks to Yoooi0 for open-sourcing the original VaM plugin and making this derivative work possible. The original project explored scene parsing, skeleton extraction, and external device communication in VaM, which provided the technical foundation and inspiration for this streamlined UDP-focused version.

## License

This project is distributed under the MIT License.

As a derivative work based in part on `Yoooi0/ToySerialController`, the repository preserves attribution to the original author alongside the new `Feel8` copyright notice. See `LICENSE.md`.
