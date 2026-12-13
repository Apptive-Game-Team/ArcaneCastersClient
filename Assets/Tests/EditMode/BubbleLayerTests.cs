using System;
using System.Collections.Generic;
using System.Linq;
using GameScene.Dto;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace WordOnline.Tests
{
    public class BubbleLayerTests
    {
        [Test]
        public void LayerChangesReuseOneTranslucentFillAndResetOnReapplication()
        {
            var owner = new GameObject("Bubble target");
            try
            {
                var rendererType = Type.GetType("GameScene.ServedObjectComponent.ServedObjectEffectRenderer, Assembly-CSharp", true);
                var renderer = Activator.CreateInstance(rendererType,
                    new Func<string, Transform>(_ => owner.transform), new Func<float>(() => 1f), 1f, 1f, 1f, 1f);
                var setEffects = rendererType.GetMethod("SetEffects");
                var effects = new List<string> { "Bubble" };
                var gauge = new Gauge { category = "BUBBLE_LAYERS", maxValue = 3 };
                var gauges = new List<Gauge> { gauge };

                int Render(int? count)
                {
                    if (count.HasValue) gauge.value = count.Value;
                    setEffects.Invoke(renderer, new object[] { effects, count.HasValue ? gauges : null });
                    var fill = owner.GetComponentsInChildren<Image>(true).Single();
                    Assert.Less(fill.color.a, 0.3f);
                    var rings = owner.GetComponentsInChildren<Graphic>(true)
                        .Single(component => component.GetType().Name == "BubbleLayerRings");
                    Assert.IsFalse(rings.raycastTarget);
                    Canvas.ForceUpdateCanvases();
                    var mesh = rings.canvasRenderer.GetMesh();
                    Assert.IsNotNull(mesh);
                    return mesh.vertexCount;
                }

                int one = Render(null);
                Assert.Greater(one, 0);
                var original = owner.transform.GetChild(0);
                Assert.AreEqual(one * 2, Render(2));
                Assert.AreEqual(one * 3, Render(3));
                Assert.AreEqual(one * 3, Render(8));
                Assert.AreEqual(one, Render(1));
                Assert.AreSame(original, owner.transform.GetChild(0));
                Assert.AreEqual(one * 3, Render(3));
                Assert.AreEqual(one, Render(null));
                Object.DestroyImmediate(original.gameObject);
                setEffects.Invoke(renderer, new object[] { null, null });
                Assert.AreEqual(one, Render(null));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }
    }
}
