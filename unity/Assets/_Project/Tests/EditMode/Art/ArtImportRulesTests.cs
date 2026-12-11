using DaoTriThuc.EditorTools.Art;
using NUnit.Framework;
using UnityEditor;

namespace DaoTriThuc.Tests.EditMode.Art
{
    public sealed class ArtImportRulesTests
    {
        [TestCase("Assets/_Project/Art/Models/Characters/Robots/SK_Robot.fbx", ModelImporterAnimationType.Generic, true)]
        [TestCase("Assets/_Project/Art/Models/Buildings/SM_Bld_House.fbx", ModelImporterAnimationType.None, false)]
        [TestCase("Assets/_Project/Art/Models/Turrets/SM_Turret_Bolt_Lv1.fbx", ModelImporterAnimationType.None, false)]
        [TestCase("Assets/_Project/Art/Models/SM_Prop.fbx", ModelImporterAnimationType.None, false)]
        [TestCase("Assets/_Project/Art/Models/CharactersExtra/SK_Other.fbx", ModelImporterAnimationType.None, false)]
        public void ForPathChoosesRigAndAnimation(string path, ModelImporterAnimationType type, bool importAnimation)
        {
            var rules = ArtImportRules.ForPath(path);
            Assert.That(rules, Is.Not.Null);
            Assert.That(rules.AnimationType, Is.EqualTo(type));
            Assert.That(rules.ImportAnimation, Is.EqualTo(importAnimation));
        }

        [TestCase("Assets/ThirdParty/Vendor/Models/SM_Rock.fbx")]
        [TestCase("Assets/_Project/Art/ModelsBackup/SM_Rock.fbx")]
        [TestCase("Assets/_Project/Art/Models")]
        [TestCase(null)]
        public void ForPathIgnoresPathsOutsideModelFolder(string path)
        {
            Assert.That(ArtImportRules.ForPath(path), Is.Null);
        }
    }
}
