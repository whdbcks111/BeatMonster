using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace _02.Scripts.Level
{
    // 안개, 빗줄기와 먼지를 배경과 배우 사이에 한 번에 그린다. 입자마다 오브젝트를 만들지 않는다.
    internal sealed class WeatherMesh : IDisposable
    {
        // 서로 다른 두 날씨와 먼지가 겹치는 순간에도 목록을 다시 할당하지 않는다.
        private const int Capacity = 512;
        private static readonly int Window = Shader.PropertyToID("_Window");
        private static readonly int Saturation = Shader.PropertyToID("_Saturation");
        private readonly List<Vector3> _points = new(Capacity * 4);
        private readonly List<Vector3> _uv = new(Capacity * 4);
        private readonly List<Color32> _colors = new(Capacity * 4);
        private readonly List<int> _indices = new(Capacity * 6);
        private readonly Mesh _mesh = new() { name = "Weather" };
        private readonly Material _material = new(Resources.Load<Shader>("BeatArt/WeatherInk"));
        private readonly MeshRenderer _renderer;
        private readonly Transform _transform;

        public WeatherMesh(Transform parent)
        {
            var obj = new GameObject("Weather");
            _transform = obj.transform;
            _transform.SetParent(parent, false);
            _mesh.MarkDynamic();
            obj.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = obj.AddComponent<MeshRenderer>();
            _renderer.enabled = false;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.lightProbeUsage = LightProbeUsage.Off;
            _renderer.sharedMaterial = _material;
        }

        public void Begin(int order, Vector3 origin, float scale, Vector4 window, float saturation)
        {
            _points.Clear();
            _uv.Clear();
            _colors.Clear();
            _indices.Clear();
            _renderer.sortingOrder = order;
            _transform.position = origin;
            _transform.localScale = new Vector3(scale, -scale, 1);
            _material.SetVector(Window, window);
            _material.SetFloat(Saturation, saturation);
        }

        public void Dab(float x, float y, float width, float height, float angle, Color color, float softness)
        {
            if (color.a < .002f) return;
            var along = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * .5f;
            var across = new Vector2(-along.y, along.x) * height;
            along *= width;
            var center = new Vector2(x, y);
            var i = _points.Count;
            _points.Add(center - along - across);
            _points.Add(center + along - across);
            _points.Add(center + along + across);
            _points.Add(center - along + across);
            _uv.Add(new Vector3(-1, -1, softness));
            _uv.Add(new Vector3(1, -1, softness));
            _uv.Add(new Vector3(1, 1, softness));
            _uv.Add(new Vector3(-1, 1, softness));
            Color32 ink = color;
            for (var k = 0; k < 4; k++) _colors.Add(ink);
            _indices.Add(i);
            _indices.Add(i + 1);
            _indices.Add(i + 2);
            _indices.Add(i);
            _indices.Add(i + 2);
            _indices.Add(i + 3);
        }

        public void End(bool drawn)
        {
            var show = drawn && _points.Count > 0;
            if (_renderer.enabled != show) _renderer.enabled = show;
            if (!show) return;
            _mesh.Clear();
            _mesh.SetVertices(_points);
            _mesh.SetUVs(0, _uv);
            _mesh.SetColors(_colors);
            _mesh.SetTriangles(_indices, 0);
        }

        public void Dispose()
        {
            Object.Destroy(_material);
            Object.Destroy(_mesh);
        }
    }
}
