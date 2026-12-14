using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace WordOnline.Tests
{
    public class HealingBatteryPrefabTests
    {
        [TestCase("LifeTree")]
        [TestCase("HealingTotem")]
        public void BatteryUsesItsOwnGreenBarAboveHealthAndLifetime(string prefabName)
        {
            var components = Resources.Load<GameObject>("Prefabs/" + prefabName)
                .GetComponentsInChildren<MonoBehaviour>(true);
            var owner = components.Single(component => component.GetType().Name == "ServedObject");
            var bars = components.Where(component => component.GetType().Name == "ServedObjectGaugeBar")
                .Select(component => new SerializedObject(component))
                .ToDictionary(bar => bar.FindProperty("gaugeCategory").stringValue);

            CollectionAssert.AreEquivalent(new[] { "HP", "TTL", "BATTERY" }, bars.Keys);
            var battery = bars["BATTERY"];
            Assert.AreSame(owner, battery.FindProperty("servedObject").objectReferenceValue);
            Assert.IsFalse(battery.FindProperty("useTeamColors").boolValue);
            Assert.Greater(battery.FindProperty("verticalOffset").floatValue,
                bars["TTL"].FindProperty("verticalOffset").floatValue);
            var slider = ((Component)battery.targetObject).GetComponentInChildren<Slider>(true);
            Assert.IsFalse(slider.interactable);
            Assert.IsFalse(slider.GetComponentInParent<GraphicRaycaster>(true).enabled);
            Color32 fill = slider.fillRect.GetComponent<Image>().color;
            Assert.AreEqual(new Color32(91, 208, 76, 255), fill);
        }
    }
}
