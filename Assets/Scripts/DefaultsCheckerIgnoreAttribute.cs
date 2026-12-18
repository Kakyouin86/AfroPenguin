using System;

/// <summary>
/// Serialized fields (or whole MonoBehaviour types) marked with this are skipped by
/// SceneDefaultsCheckerRuntime (per-zone camera
/// offsets, view presets, scene-baked menu scale, etc.).
/// </summary>
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public sealed class DefaultsCheckerIgnoreAttribute : Attribute
{
}
