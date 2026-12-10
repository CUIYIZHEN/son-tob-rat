using NUnit.Framework;
using UnityEngine;

namespace SonTob.Tests
{
    /// <summary>게임이 Resources/Art에서 찾는 그림 파일이 빌드에 들어가는지(이름이 틀리면 화면에 도형이나 글자만 나온다).</summary>
    public class ArtTests
    {
        [TestCase("map_day")]
        [TestCase("dawn")]
        [TestCase("cut_sarang")]
        [TestCase("cut_gotgan")]
        [TestCase("cut_magu")]
        [TestCase("end_success")]
        [TestCase("end_fail")]
        [TestCase("end_stepsout")]
        [TestCase("rat_front")] [TestCase("rat_back")] [TestCase("rat_curled")]
        [TestCase("cat_front")] [TestCase("cat_back")]
        [TestCase("lord_front")] [TestCase("lord_back")] [TestCase("lord_run_front")] [TestCase("lord_run_back")]
        [TestCase("real_front")] [TestCase("real_back")]
        [TestCase("chanmo_front")] [TestCase("chanmo_back")]
        [TestCase("kid_front")] [TestCase("kid_back")]
        [TestCase("peddler_front")] [TestCase("peddler_back")]
        [TestCase("farmer_front")] [TestCase("farmer_back")]
        [TestCase("i_paw")] [TestCase("i_eye")] [TestCase("i_box")] [TestCase("i_boxcheck")] [TestCase("i_nail")]
        [TestCase("i_stamp")] [TestCase("i_book")] [TestCase("i_trap")] [TestCase("i_rice")]
        [TestCase("i_seen")] [TestCase("i_think")] [TestCase("i_catpaw")]
        [TestCase("p_day")] [TestCase("p_night")] [TestCase("box")]
        [TestCase("b_norm")] [TestCase("b_press")] [TestCase("b_dis")] [TestCase("b_ready")]
        [TestCase("g_empty")] [TestCase("g_full")]
        public void ArtIsInResources(string name)
        {
            Assert.IsNotNull(Resources.Load<Texture2D>("Art/" + name), name + ".png가 Assets/Resources/Art에 없다");
        }
    }
}
