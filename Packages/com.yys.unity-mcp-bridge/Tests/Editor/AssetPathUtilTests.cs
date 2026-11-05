using System;
using System.IO;
using NUnit.Framework;
using UnityMcp.Utils;
using UnityEngine;

namespace UnityMcp.Tests
{
    public class AssetPathUtilTests
    {
        [Test]
        public void NormalizeAssetPath_NormalizesSeparators()
        {
            Assert.AreEqual("Assets/Scripts/Foo.cs", AssetPathUtil.NormalizeAssetPath("Assets\\Scripts\\Foo.cs"));
        }

        [Test]
        public void NormalizeAssetPath_RemovesDotSegments()
        {
            Assert.AreEqual("Assets/Foo/Bar.cs", AssetPathUtil.NormalizeAssetPath("Assets/./Foo/Bar.cs"));
        }

        [Test]
        public void NormalizeAssetPath_RejectsTraversal()
        {
            Assert.Throws<ArgumentException>(() => AssetPathUtil.NormalizeAssetPath("Assets/../Evil.cs"));
        }

        [Test]
        public void NormalizeAssetPath_RejectsAbsolutePath()
        {
            Assert.Throws<ArgumentException>(() => AssetPathUtil.NormalizeAssetPath("C:/Evil.cs"));
        }

        [Test]
        public void RequireAssetFile_RejectsWrongExtension()
        {
            Assert.Throws<ArgumentException>(() => AssetPathUtil.RequireAssetFile("Assets/Foo.txt", ".cs"));
        }

        [Test]
        public void GetFullPath_StaysUnderAssets()
        {
            var fullPath = AssetPathUtil.GetFullPath("Assets/Foo/Bar.cs");
            StringAssert.StartsWith(Path.GetFullPath(Application.dataPath), fullPath);
        }
    }
}
