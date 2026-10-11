// [TAMIAUW PATCH] Feel 5.6.1 memakai AudioResource / AudioSource.resource yang baru ada sejak Unity 2023.2.
// File ini membuat Feel bisa dikompilasi di Unity 2022.3. Di Unity 2023.2+ file ini tidak berpengaruh.
using UnityEngine;

#if !UNITY_2023_2_OR_NEWER
namespace UnityEngine.Audio
{
	// Pengganti kosong. Di Unity 2022.3 field AudioResource selalu null, jadi Feel memakai AudioClip biasa.
	public abstract class AudioResource : ScriptableObject { }
}
#endif

namespace MoreMountains.Tools
{
	public static class TamiauwAudioResourceCompat
	{
		public static bool HasResource(AudioSource source)
		{
			#if UNITY_2023_2_OR_NEWER
			return source.resource != null;
			#else
			return false;
			#endif
		}

		public static void SetResource(AudioSource source, UnityEngine.Audio.AudioResource resource)
		{
			#if UNITY_2023_2_OR_NEWER
			source.resource = resource;
			#else
			Debug.LogWarning("[Feel] AudioResource tidak didukung di Unity 2022.3. Pakai AudioClip.");
			#endif
		}
	}
}
