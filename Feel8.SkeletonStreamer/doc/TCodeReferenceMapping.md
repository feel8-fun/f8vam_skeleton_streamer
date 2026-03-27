# TCode Reference Mapping

This note explains how the original `ToySerialController` maps a `target` transform relative to a `reference` transform into TCode-style motion axes.

## TCode Axis Convention

According to the TCode specification:

- `L0` is positive up relative to the user
- `L1` is positive moving away from the user
- `L2` is positive moving to the user's left
- `R0`, `R1`, `R2` are positive according to the right-hand rule around `L0`, `L1`, `L2`

Reference:

- TCode specification: <https://github.com/multiaxis/TCode-Specification>

Visual reference from the TCode specification:

![TCode axes](./axes.png)

## Reference And Target Frames

In the original `ToySerialController`, the actual motion projection is performed in `TCodeDevice.UpdateXTarget()` and `TCodeDevice.UpdateRTarget()`.

Relevant source files:

- `ToySerialController/src/Device/TCodeDevice.cs`
- `ToySerialController/src/MotionSource/IMotionSource.cs`
- `ToySerialController/src/MotionSource/CompositeMotionSource.cs`

The motion source provides:

- `ReferencePosition`
- `ReferenceUp`
- `ReferenceRight`
- `ReferenceForward`
- `ReferenceLength`
- `ReferenceRadius`
- `ReferencePlaneNormal`
- `ReferencePlaneTangent`
- `TargetPosition`
- `TargetUp`
- `TargetRight`
- `TargetForward`

The effective geometric interpretation is:

```text
                + ReferenceUp
                     ^
                     |
                     |    Reference axis
                     |
ReferencePosition o--+------------------------>
                    /                         + ReferenceForward
                   /
                  /
         + ReferenceRight

TargetPosition is measured relative to ReferencePosition.

L0 uses the projection of the target onto the reference axis.
L1 uses signed offset along ReferenceForward, inside the reference plane.
L2 uses signed offset along ReferenceRight, inside the reference plane.

R0/R1/R2 compare the target orientation against either:
- the reference frame itself, or
- the reference plane frame
```

## Important Note About L1 And L2

In the real output code:

- `L1` is computed from `ReferenceForward`
- `L2` is computed from `ReferenceRight`

That mapping comes from `TCodeDevice.UpdateXTarget()`, which is the code that actually drives the device output.

There is a separate helper test motion source in `RangeTestMotionSource` where `L1` and `L2` appear swapped. That helper should not be treated as the authoritative mapping for production output.

## How ToySerialController Computes Relative Motion

### L0

The plugin projects the target onto the reference axis:

```text
closestPoint = ReferencePosition + ReferenceUp * clamp(dot(TargetPosition - ReferencePosition, ReferenceUp), 0, ReferenceLength)
```

Then it converts that projected distance into a normalized stroke-like value:

```text
L0 = 1 - clamp01(distance(closestPoint, ReferencePosition) / ReferenceLength)
```

Meaning:

- near the reference base -> `L0` close to `1`
- near the reference tip -> `L0` close to `0`

So the internal geometric direction and the final TCode output direction are not identical by default. The plugin intentionally flips the axis here, then relies on output configuration and device conventions afterward.

### L1 And L2

The plugin computes the position difference first:

```text
diff = TargetPosition - ReferencePosition
```

Then it removes the component orthogonal to the motion plane:

```text
diffOnPlane = ProjectOnPlane(diff, ReferencePlaneNormal)
```

Then it extracts signed offsets:

```text
L1 = signed magnitude of projection on ReferenceForward
L2 = signed magnitude of projection on ReferenceRight
```

Geometrically:

```text
plane offset = diff projected into the reference plane

L1 = dot(plane offset, ReferenceForward)
L2 = dot(plane offset, ReferenceRight)
```

### R0, R1, R2

For rotation, the plugin compares the target orientation against a basis:

- `Target-Reference` mode uses:
  - `ReferenceUp`
  - `ReferenceRight`
  - `ReferenceForward`
- `Target-Plane` mode uses:
  - `ReferencePlaneNormal`
  - `ReferencePlaneTangent`
  - `cross(ReferencePlaneTangent, ReferencePlaneNormal)`

Then it computes:

- `R0`: twist around the `up` axis
- `R1`: signed bend around the `forward` axis
- `R2`: signed bend around the `right` axis

## Python Example

The example below mirrors the production math closely enough for an external consumer. It assumes you already reconstructed `reference` and `target` vectors from your UDP bone stream.

```python
import numpy as np


def normalize(v: np.ndarray) -> np.ndarray:
    n = np.linalg.norm(v)
    if n <= 1e-8:
        return np.zeros(3, dtype=np.float32)
    return v / n


def project(v: np.ndarray, axis: np.ndarray) -> np.ndarray:
    axis_n = normalize(axis)
    return axis_n * np.dot(v, axis_n)


def project_on_plane(v: np.ndarray, plane_normal: np.ndarray) -> np.ndarray:
    return v - project(v, plane_normal)


def signed_angle(a: np.ndarray, b: np.ndarray, axis: np.ndarray) -> float:
    a_n = normalize(a)
    b_n = normalize(b)
    axis_n = normalize(axis)
    cross = np.cross(a_n, b_n)
    sin_v = np.dot(cross, axis_n)
    cos_v = np.clip(np.dot(a_n, b_n), -1.0, 1.0)
    return np.arctan2(sin_v, cos_v)


def compute_relative_motion(reference: dict, target: dict) -> dict:
    ref_pos = np.asarray(reference["position"], dtype=np.float32)
    ref_up = normalize(np.asarray(reference["up"], dtype=np.float32))
    ref_right = normalize(np.asarray(reference["right"], dtype=np.float32))
    ref_forward = normalize(np.asarray(reference["forward"], dtype=np.float32))
    ref_plane_normal = normalize(np.asarray(reference["plane_normal"], dtype=np.float32))
    ref_plane_tangent = normalize(np.asarray(reference["plane_tangent"], dtype=np.float32))
    ref_length = float(reference["length"])

    target_pos = np.asarray(target["position"], dtype=np.float32)
    target_up = normalize(np.asarray(target["up"], dtype=np.float32))
    target_right = normalize(np.asarray(target["right"], dtype=np.float32))

    diff = target_pos - ref_pos

    axis_distance = np.clip(np.dot(diff, ref_up), 0.0, ref_length)
    closest_point = ref_pos + ref_up * axis_distance

    if ref_length > 1e-8:
        l0 = 1.0 - np.clip(axis_distance / ref_length, 0.0, 1.0)
    else:
        l0 = 1.0

    diff_on_plane = project_on_plane(diff, ref_plane_normal)
    l1 = float(np.dot(diff_on_plane, ref_forward))
    l2 = float(np.dot(diff_on_plane, ref_right))

    corrected_right = project_on_plane(target_right, ref_up)
    if np.dot(corrected_right, ref_right) < 0.0:
        corrected_right = corrected_right - 2.0 * project(corrected_right, ref_right)

    r0 = signed_angle(ref_right, corrected_right, ref_up) / np.pi
    r1 = -signed_angle(ref_up, project_on_plane(target_up, ref_forward), ref_forward) / (np.pi / 2.0)
    r2 = signed_angle(ref_up, project_on_plane(target_up, ref_right), ref_right) / (np.pi / 2.0)

    return {
        "closest_point": closest_point,
        "L0": float(l0),
        "L1": float(l1),
        "L2": float(l2),
        "R0": float(r0),
        "R1": float(r1),
        "R2": float(r2),
    }
```

## Reconstructing The Reference From SkeletonStreamer Bones

For the current `SkeletonStreamer` UDP format, a practical mapping is:

- `ReferenceStart` -> `ReferencePosition`
- `ReferenceEnd - ReferenceStart` -> reference axis direction and length
- `PlaneEnd - PlaneStart` -> plane tangent direction
- `ReferenceStart` quaternion or `PlaneStart` quaternion -> reference orientation hint

One convenient reconstruction is:

```python
reference_up = normalize(reference_end - reference_start)
reference_length = np.linalg.norm(reference_end - reference_start)
reference_plane_tangent = normalize(plane_end - plane_start)
reference_plane_normal = normalize(np.cross(reference_up, reference_plane_tangent))
reference_forward = normalize(np.cross(reference_plane_tangent, reference_up))
reference_right = reference_plane_tangent
```

If your downstream system wants exact parity with the original plugin, keep in mind:

- `L1` comes from `ReferenceForward`
- `L2` comes from `ReferenceRight`
- `L0` is inverted after projection onto the axis
