using System.Collections;
using System.Collections.Generic;
using TapsellSimpleJSON;
using UnityEngine;
using UnityEngine.Networking;

#if UNITY_EDITOR
using UnityEditor;
using System.IO;

namespace TapsellSDK.Editor {
	[InitializeOnLoad]
	public class TapsellEditor : MonoBehaviour {

		static TapsellEditor ()
		{
			loadRequiredAssets ();
			// Unity 6 blocks plain-HTTP requests, so use HTTPS. The update check is optional:
			// never let a network failure throw from this static constructor.
			try {
				UnityWebRequest wwwUpdate = UnityWebRequest.Get("https://api.tapsell.ir/v2/sdks/unity/versions/latest");
				wwwUpdate.SendWebRequest ();
				TapsellContinuationManager.StartCoroutine (CheckTapsellUpdate (wwwUpdate), () => wwwUpdate.isDone);
			} catch (System.Exception e) {
				Debug.LogWarning ("Tapsell update check skipped: " + e.Message);
			}
		}

		static IEnumerator CheckTapsellUpdate (UnityWebRequest wwwUpdate)
		{
			while (!wwwUpdate.isDone) yield return null;
			if (wwwUpdate.result != UnityWebRequest.Result.Success) {
				wwwUpdate.Dispose ();
				yield break;
			}
			JSONNode node = JSONNode.Parse (wwwUpdate.downloadHandler.text);
			wwwUpdate.Dispose ();
			string latestVersion = null;

			if (node != null) {
				string pluginVersion = node ["pluginVersion"].Value;
				//string androidSDKVersion = node ["androidSDKVersion"].Value;
				//string iosSDKVersion = node ["iosSDKVersion"].Value;
				//Debug.Log ("Plugin version: "+pluginVersion);
				TapsellSettings.setLatestPluginVersion (pluginVersion);
				latestVersion = pluginVersion;
			} else {
				latestVersion = TapsellSettings.getLatestPluginVersion ();
			}

			if(latestVersion != null)
			{
				bool newVersionAvailable = false;
				bool versionsAreEqual = true;
				string currentVersion = TapsellSettings.getPluginVersion ();
				string[] pluginVersions = currentVersion.Split (new string[]{"."}, System.StringSplitOptions.None);
				string[] latestVersions = latestVersion.Split (new string[]{"."}, System.StringSplitOptions.None);
				for(int i=0;i<pluginVersions.Length && i<latestVersions.Length;i++)
				{
					try {
						int newV = int.Parse(latestVersions[i]);
						int curV = int.Parse(pluginVersions[i]);

						if ( newV > curV )
						{
							newVersionAvailable = true;
						}
						if ( newV != curV )
						{
							versionsAreEqual = false;
						}
					} catch {
						versionsAreEqual = false;
					}
				}
				if(versionsAreEqual && currentVersion.Length<latestVersion.Length)
				{
					newVersionAvailable = true;
				}

				if(newVersionAvailable)
				{
					TapsellUpdateWindow window = (TapsellUpdateWindow)EditorWindow.GetWindow(typeof(TapsellUpdateWindow));
					window.ShowPopup();
				}
			}
		}

		public static Texture2D tapsellLogo;

		public static string WhereIs(string _file)
		{
			string[] assets = { Path.DirectorySeparatorChar + "Assets" + Path.DirectorySeparatorChar};
			FileInfo[] myFile = new DirectoryInfo ("Assets").GetFiles (_file, SearchOption.AllDirectories);
			string[] temp = myFile [0].ToString ().Split (assets, 2, System.StringSplitOptions.None);
			return "Assets" + Path.DirectorySeparatorChar + temp [1];
		}

		public static void loadRequiredAssets()
		{
			if(tapsellLogo == null)
			{
				tapsellLogo = (Texture2D)AssetDatabase.LoadAssetAtPath(WhereIs("TapsellLogo.png"), typeof(Texture2D));
			}
		}

	}
}
#endif