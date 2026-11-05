using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityMcp.Utils;
using UnityEngine;

namespace UnityMcp.Tests
{
    public class GameObjectPathUtilTests
    {
        private GameObject _root;
        private GameObject _inactiveChild;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("McpTestRoot");
            _inactiveChild = new GameObject("InactiveChild");
            _inactiveChild.transform.SetParent(_root.transform, false);
            _inactiveChild.SetActive(false);
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null)
            {
                UnityEngine.Object.DestroyImmediate(_root);
            }
        }

        [Test]
        public void Find_FindsInactiveChildByPath()
        {
            Assert.AreEqual(_inactiveChild, GameObjectPathUtil.Find("McpTestRoot/InactiveChild"));
        }

        [Test]
        public void FindByInstanceId_FindsInactiveChild()
        {
            Assert.AreEqual(_inactiveChild, GameObjectPathUtil.FindByInstanceId(_inactiveChild.GetInstanceID()));
        }

        [Test]
        public void ResolveRequired_RequiresPathOrInstanceId()
        {
            Assert.Throws<ArgumentException>(() => GameObjectPathUtil.ResolveRequired(new Dictionary<string, object>()));
        }
    }
}
