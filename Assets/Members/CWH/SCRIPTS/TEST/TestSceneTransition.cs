using UnityEngine;
using UnityEngine.SceneManagement;

namespace CWH.SCRIPTS.TEST
{
    public class TestSceneTransition : MonoBehaviour
    {
        public void LodaScene()
        {
            SceneManager.LoadScene("TestEndScene");
        }
    }
}