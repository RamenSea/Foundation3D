using NUnit.Framework;
using RamenSea.Foundation3D.Extensions;
using UnityEngine;

namespace RamenSea.Foundation3DEditorTests.Extensions
{
    public class GameObjectExtensionsTests
    {
        private GameObject _gameObject;

        [SetUp]
        public void SetUp() => _gameObject = new GameObject("Test");

        [TearDown]
        public void TearDown()
        {
            if (_gameObject != null)
            {
                Object.DestroyImmediate(_gameObject);
            }
        }

        [Test]
        public void AddGetComponentAddsOnlyAMissingComponent()
        {
            var added = _gameObject.AddGetComponent<BoxCollider>();
            Assert.IsTrue(added != null);
            Assert.AreSame(added, _gameObject.AddGetComponent<BoxCollider>());
            Assert.AreEqual(1, _gameObject.GetComponents<BoxCollider>().Length);
        }

        [Test]
        public void DestroyInEditModeWorksAtOnce()
        {
            _gameObject.Destroy();
            Assert.IsTrue(_gameObject == null);
        }
    }
}
