using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace DaoTriThuc.Tests.PlayMode
{
    public sealed class UiDocumentSmokeTests
    {
        [UnityTest]
        public IEnumerator EmptyDocumentAttachesToRuntimePanel()
        {
            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            var owner = new GameObject("Test UI Document");
            try
            {
                var document = owner.AddComponent<UIDocument>();
                document.panelSettings = settings;
                yield return null;
                Assert.That(document.rootVisualElement, Is.Not.Null);
                Assert.That(document.rootVisualElement.panel, Is.Not.Null);
            }
            finally
            {
                Object.Destroy(owner);
                Object.Destroy(settings);
            }
            yield return null;
        }
    }
}
