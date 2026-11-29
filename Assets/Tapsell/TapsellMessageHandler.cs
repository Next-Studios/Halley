using System;
using TapsellSDK;
using UnityEngine;
using UnityEngine.Scripting;

public class TapsellMessageHandler : MonoBehaviour {

	[Preserve]
	public void NotifyAdAvailable (String body) {
		TapsellAd result = new TapsellAd ();
		result = JsonUtility.FromJson<TapsellAd> (body);
		Debug.Log ("notifyAdAvailable:" + result.zoneId + ":" + result.adId);
		Tapsell.OnAdAvailable (result);
	}

	[Preserve]
	public void NotifyBannerFilled (String zoneId) {
		Debug.Log ("notifyBannerFilled:" + zoneId);
		Tapsell.OnBannerRequestFilled (zoneId);
	}

	[Preserve]
	public void NotifyNativeBannerFilled (String body) {
		TapsellNativeBannerAd result = new TapsellNativeBannerAd ();
		result = JsonUtility.FromJson<TapsellNativeBannerAd> (body);
		Debug.Log ("notifyNativeBannerFilled:" + result.zoneId + ":" + result.adId);
		Tapsell.OnNativeBannerFilled (result);
	}

	[Preserve]
	public void NotifyError (String body) {
		TapsellError error = new TapsellError ();
		error = JsonUtility.FromJson<TapsellError> (body);
		Debug.Log ("notifyError:" + error.zoneId + ":" + error.message);
		Tapsell.OnError (error);
	}

	[Preserve]
	public void NotifyNoAdAvailable (String zoneId) {
		Debug.Log ("notifyNoAdAvailable:" + zoneId);
		Tapsell.OnNoAdAvailable (zoneId);
	}

	[Preserve]
	public void NotifyExpiring (String body) {
		TapsellAd result = new TapsellAd ();
		result = JsonUtility.FromJson<TapsellAd> (body);
		Debug.Log ("notifyExpiring:" + result.zoneId + ":" + result.adId);
		Tapsell.OnExpiring (result);
	}

	[Preserve]
	public void NotifyNoNetwork (String zoneId) {
		Debug.Log ("notifyNoNetwork:" + zoneId);
		Tapsell.OnNoNetwork (zoneId);
	}

	[Preserve]
	public void NotifyHideBanner (String zoneId) {
		Debug.Log ("notifyHideBanner:" + zoneId);
		Tapsell.OnHideBanner (zoneId);
	}

	[Preserve]
	public void NotifyOpened (String body) {
		TapsellAd result = new TapsellAd ();
		result = JsonUtility.FromJson<TapsellAd> (body);
		Debug.Log ("notifyOpened:" + result.zoneId + ":" + result.adId);
		Tapsell.OnOpened (result);
	}

	[Preserve]
	public void NotifyClosed (String body) {
		TapsellAd result = new TapsellAd ();
		result = JsonUtility.FromJson<TapsellAd> (body);
		Debug.Log ("notifyClosed:" + result.zoneId + ":" + result.adId);
		Tapsell.OnClosed (result);
	}

	[Preserve]
	public void NotifyShowFinished (String body) {
		TapsellAdFinishedResult result = new TapsellAdFinishedResult ();
		result = JsonUtility.FromJson<TapsellAdFinishedResult> (body);
		Debug.Log ("notifyShowFinished:" + result.zoneId + ":" + result.adId + ":" + result.rewarded);
		Tapsell.OnAdShowFinished (result);
	}

}