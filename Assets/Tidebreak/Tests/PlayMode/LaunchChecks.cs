using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Tidebreak.Tests
{
    public class LaunchChecks
    {
        [UnityTest]
        public IEnumerator RegattaStartsWithARealCameraAndClosedCourse()
        {
            yield return SceneManager.LoadSceneAsync("Regatta");
            yield return null;
            var app=GameObject.Find("TIDEBREAK").GetComponent<Regatta>();
            Assert.NotNull(app);
            Assert.IsTrue(app.Lens.isActiveAndEnabled);
            Assert.Greater(app.Track.Lines.Length,10);
            Assert.Greater(app.Track.Length,3_000);
        }
    }
}
