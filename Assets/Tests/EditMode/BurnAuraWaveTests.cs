using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WordOnline.Tests
{
    public class BurnAuraWaveTests
    {
        [TestCase("FireSpirit", "fire_spirit")]
        [TestCase("MagmaSpirit", "magma_spirit")]
        public void WaveExpandsToTheBurnRadiusThenDisappears(string prefabName, string parameterObject)
        {
            var prefab = Resources.Load<GameObject>($"Prefabs/{prefabName}");
            Assert.That(prefab, Is.Not.Null);
            var wave = prefab.GetComponentsInChildren<MonoBehaviour>()
                .Single(component => component.GetType().Name == "BurnAuraWave");
            Assert.That(wave.transform.parent, Is.EqualTo(prefab.transform));
            Assert.That(wave.GetComponent<SpriteRenderer>().enabled, Is.False);
            var components = wave.GetComponents<MonoBehaviour>();
            Assert.That(components.Any(component => component.GetType().Name == "GroundPinnedChild"), Is.True);
            var scaler = new SerializedObject(components.Single(component => component.GetType().Name == "AuraRadiusScaler"));
            Assert.That(scaler.FindProperty("gameObjectName").stringValue, Is.EqualTo(parameterObject));
            Assert.That(scaler.FindProperty("parameterName").stringValue, Is.EqualTo("sub_attack_range"));
            Assert.That(scaler.FindProperty("radiusMultiplier").floatValue, Is.EqualTo(1f));
            var configuredFrames = new SerializedObject(wave).FindProperty("waveFrames");
            Assert.That(configuredFrames.arraySize, Is.EqualTo(6));
            var frames = Enumerable.Range(0, 6).Select(index =>
                (Sprite)configuredFrames.GetArrayElementAtIndex(index).objectReferenceValue).ToArray();
            Assert.That(frames.All(frame => frame != null), Is.True);
            Assert.That(frames.Distinct().Count(), Is.EqualTo(6));

            GameObject instance = Object.Instantiate(wave.gameObject);
            try
            {
                var renderer = instance.GetComponent<SpriteRenderer>();
                var controller = instance.GetComponent(wave.GetType());
                var sprite = renderer.sprite;
                var fullScale = new Vector3(4f * sprite.pixelsPerUnit / sprite.rect.width,
                    4f * sprite.pixelsPerUnit / sprite.rect.height, 1f);
                // 반경 2로 크기를 정한 AuraRadiusScaler 이후의 여섯 자세를 검증한다.
                instance.transform.localScale = fullScale;
                var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                wave.GetType().GetMethod("Start", flags).Invoke(controller, null);
                var renderFrame = wave.GetType().GetMethod("RenderFrame", flags);
                Assert.That(renderer.enabled, Is.False);

                float previousRadius = 0f;
                for (int index = 0; index < 6; index++)
                {
                    renderFrame.Invoke(controller, new object[] { 0.45f + 0.1f * index });
                    Assert.That(renderer.enabled, Is.True);
                    Assert.That(renderer.sprite, Is.SameAs(frames[index]));
                    Assert.That(renderer.sprite.rect, Is.EqualTo(sprite.rect));
                    Assert.That(renderer.sprite.pivot, Is.EqualTo(sprite.pivot));
                    Assert.That(renderer.sprite.pixelsPerUnit, Is.EqualTo(sprite.pixelsPerUnit));
                    float radius = instance.transform.localScale.x * sprite.rect.width / (2f * sprite.pixelsPerUnit);
                    Assert.That(radius, Is.GreaterThan(previousRadius).And.LessThanOrEqualTo(2.0001f));
                    previousRadius = radius;
                }

                Assert.That(previousRadius, Is.EqualTo(2f).Within(0.0001f));
                renderFrame.Invoke(controller, new object[] { 0.1f });
                Assert.That(renderer.enabled, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }
    }
}
