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
        public void OnlyBlockedHitsPopTheOuterLayerAndTheLastBurstSurvivesRemoval()
        {
            var hit = Newtonsoft.Json.JsonConvert.DeserializeObject<GameScene.Dto.Event.GameEvent>(
                @"{""type"":""bubblePop"",""actorId"":42,""targetId"":0}");
            Assert.AreEqual(42, ((GameScene.Dto.Event.BubblePopEvent)hit).actorId);
            var owner = new GameObject("Bubble target");
            try
            {
                var type = Type.GetType("GameScene.ServedObjectComponent.ServedObjectEffectRenderer, Assembly-CSharp", true);
                var renderer = Activator.CreateInstance(type,
                    new Func<string, Transform>(_ => owner.transform), new Func<float>(() => 1f), 1f, 1f, 1f, 1f);
                var effects = new List<string> { "Bubble" };
                var gauge = new Gauge { category = "BUBBLE_LAYERS", maxValue = 3, value = 3 };
                var args = new object[] { effects, new List<Gauge> { gauge } };
                var set = type.GetMethod("SetEffects");
                var pop = type.GetMethod("PopBubble");
                set.Invoke(renderer, args);
                var fill = owner.GetComponentInChildren<Image>();
                int Bursts() => owner.GetComponentsInChildren<Graphic>()
                    .Count(component => component.GetType().Name == "BubbleBurst");
                gauge.value = 2;
                set.Invoke(renderer, args);
                Assert.AreEqual(0, Bursts());
                float before = fill.rectTransform.localScale.x;
                pop.Invoke(renderer, null);
                Assert.Less(fill.rectTransform.localScale.x, before);
                Assert.AreEqual(1, Bursts());
                pop.Invoke(renderer, null);
                pop.Invoke(renderer, null);
                Assert.AreEqual(0f, fill.rectTransform.localScale.x);
                Object.DestroyImmediate(owner.transform.GetChild(0).gameObject);
                Assert.AreEqual(2, Bursts());
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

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
