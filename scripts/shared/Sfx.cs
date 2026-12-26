using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using Metroidvania.Save;

namespace Metroidvania.Shared;

// Folder+key convention instead of one string constant per file (same idea PlayVoice already used
// for locale lookup) — dropping a new file into a category folder needs zero code changes, and
// numbered variants ("Sword Attack 1.wav", "Sword Attack 2.wav", ...) are picked at random from a
// plain base key ("Sword Attack") instead of every caller having to alternate indices by hand.
public static class Sfx
{
	private const string BasePath = "res://assets/audio/Sonidos/";
	private const string VoiceBasePath = "res://assets/audio/Voces/";
	private const string VoiceFallbackLocale = "en";

	// Slight per-play pitch wobble so a sound repeated many times in a row (footsteps, sword
	// swings) doesn't read as a mechanical loop.
	private const float PitchVariance = 0.08f;

	private static readonly Random Rng = new();
	private static readonly Dictionary<string, string[]> FolderCache = new();

	// category: subfolder under Sonidos/, e.g. "Combat/Sword". key: base file name without the
	// trailing " N" variant number or extension, e.g. "Sword Attack" for "Sword Attack 1.wav".
	public static void Play(Node context, string category, string key, float volumeDb = 0f)
	{
		PlayStream(context, LoadVariant(category, key), volumeDb);
	}

	// Positional variant for world-space sound sources (traps, enemies) that can be far from the
	// camera — Play() above is non-positional and was fine as long as every caller was the player
	// (always on/near camera), but that made hazards like ArrowTrap audible at full volume from
	// anywhere on the map.
	public static void PlayAt(Node2D context, string category, string key, float maxDistance = 900f, float volumeDb = 0f)
	{
		PlayStreamAt(context, LoadVariant(category, key), maxDistance, volumeDb: volumeDb);
	}

	// Drop files under res://assets/audio/Voces/<locale>/<key>.(wav|mp3|ogg) (locale = "es"/"en"/"pt")
	// and this picks the current language, falling back to English (the recorded voice-over) if that
	// locale's line is missing.
	// The voice clip for a key in the current language (English, then Spanish as fallbacks), or null.
	public static AudioStream LoadVoice(string key)
	{
		string locale = LocaleManager.Instance?.CurrentLocale ?? VoiceFallbackLocale;
		AudioStream stream = LoadVoiceStream(locale, key);
		if (stream is null && locale != VoiceFallbackLocale)
			stream = LoadVoiceStream(VoiceFallbackLocale, key);
		// Lines recorded only in Spanish (older NPC barks) still play in any language.
		if (stream is null && locale != "es" && VoiceFallbackLocale != "es")
			stream = LoadVoiceStream("es", key);
		return stream;
	}

	// How far a spoken line carries once the player walks away from whoever said it.
	public const float VoiceMaxDistance = 1100f;

	// source: who is talking, when it's someone in the world (an NPC). The line then comes from
	// there and fades as the player walks away; without one (narration, cinematics) it plays flat.
	public static void PlayVoice(Node context, string key, Node2D source = null)
	{
		AudioStream stream = LoadVoice(key);

		// One voice at a time: advancing the dialogue cuts the previous line instead of stacking
		// them. And no pitch wobble — that's for repeated SFX; on a voice it changes who's talking.
		// Short fades on both ends: the generated clips don't start/end exactly at silence, and a
		// hard start or cut is heard as a click when the lines change.
		if (GodotObject.IsInstanceValid(_voicePlayer))
		{
			Node previous = _voicePlayer;
			if ((bool)previous.Get("playing"))
			{
				Tween fadeOut = previous.CreateTween();
				fadeOut.TweenProperty(previous, "volume_db", VoiceSilentDb, VoiceFadeOut);
				fadeOut.TweenCallback(Callable.From(previous.QueueFree));
			}
			else
			{
				previous.QueueFree();
			}
		}
		_voicePlayer = null;
		if (stream is null || context.GetTree()?.CurrentScene is not Node scene)
			return;
		Node player;
		if (GodotObject.IsInstanceValid(source))
		{
			var positional = new AudioStreamPlayer2D
			{
				Stream = stream, ProcessMode = Node.ProcessModeEnum.Always, VolumeDb = VoiceSilentDb,
				MaxDistance = VoiceMaxDistance, Attenuation = 1.6f, PanningStrength = 0.5f,
			};
			scene.AddChild(positional);
			positional.GlobalPosition = source.GlobalPosition + new Vector2(0f, -40f);
			positional.Finished += positional.QueueFree;
			positional.Play();
			player = positional;
		}
		else
		{
			var flat = new AudioStreamPlayer { Stream = stream, ProcessMode = Node.ProcessModeEnum.Always, VolumeDb = VoiceSilentDb };
			scene.AddChild(flat);
			flat.Finished += flat.QueueFree;
			flat.Play();
			player = flat;
		}
		Tween fades = player.CreateTween();
		fades.TweenProperty(player, "volume_db", 0f, VoiceFadeIn);
		// ...and out just before its natural end, in case the clip ends off-silence too.
		double hold = stream.GetLength() - VoiceFadeIn - VoiceFadeOut;
		if (hold > 0.0)
		{
			fades.TweenInterval(hold);
			fades.TweenProperty(player, "volume_db", VoiceSilentDb, VoiceFadeOut);
		}
		_voicePlayer = player;
	}

	private const float VoiceSilentDb = -60f;
	private const float VoiceFadeIn = 0.05f;
	private const float VoiceFadeOut = 0.08f;

	// AudioStreamPlayer (flat) or AudioStreamPlayer2D (an NPC speaking from somewhere in the world).
	private static Node _voicePlayer;

	public static bool IsVoicePlaying => GodotObject.IsInstanceValid(_voicePlayer) && (bool)_voicePlayer.Get("playing");

	// Cuts the current voice line (a skipped cinematic), with the usual short fade.
	public static void StopVoice()
	{
		if (!GodotObject.IsInstanceValid(_voicePlayer))
			return;
		Node previous = _voicePlayer;
		_voicePlayer = null;
		Tween fadeOut = previous.CreateTween();
		fadeOut.TweenProperty(previous, "volume_db", VoiceSilentDb, VoiceFadeOut);
		fadeOut.TweenCallback(Callable.From(previous.QueueFree));
	}

	private static readonly string[] VoiceExtensions = { ".wav", ".mp3", ".ogg" };

	private static AudioStream LoadVoiceStream(string locale, string key)
	{
		string basePath = $"{VoiceBasePath}{locale}/{key}";
		foreach (string extension in VoiceExtensions)
		{
			string path = basePath + extension;
			if (ResourceLoader.Exists(path))
				return GD.Load<AudioStream>(path);
		}

		return null;
	}

	// Resolves a category/key to a stream without playing it — for callers that need to own their
	// own AudioStreamPlayer (e.g. a looping ambience that must outlive a single one-shot playback,
	// unlike Play/PlayAt's fire-and-forget players which free themselves when finished).
	public static AudioStream Load(string category, string key) => LoadVariant(category, key);

	private static AudioStream LoadVariant(string category, string key)
	{
		string folder = BasePath + category;
		string fileName = PickVariantFile(folder, key);
		if (fileName is null)
		{
			GD.PushWarning($"Sfx: no file found for \"{category}/{key}\"");
			return null;
		}

		return GD.Load<AudioStream>(folder + "/" + fileName);
	}

	// Some packs number variants as a trailing suffix ("Sword Attack 1.wav"), others as a leading
	// prefix ("01. Damage Grunt (Male).wav") — strip a leading "N." / "N " prefix before comparing
	// so either convention resolves to the same plain key.
	private static readonly System.Text.RegularExpressions.Regex LeadingNumberPrefix =
		new(@"^\d+\.?\s*", System.Text.RegularExpressions.RegexOptions.Compiled);

	// Matches "<key>.wav", "<key> <N>.wav", and "<N>. <key>.wav" (any numbered variant, either
	// convention) — never a name that merely starts with key (e.g. key "Sword Attack" must not
	// pick up "Sword Attack Extra.wav").
	// Optional sounds (a character's combat barks): plays if the folder has the key, silently does
	// nothing otherwise — so the hooks can exist before the recordings do.
	// maxSeconds > 0 cuts the clip there with a short fade: a grunt that trails into breathing reads
	// as something else entirely, so enemy voices keep only the bite.
	public static void PlayIfExistsAt(Node2D context, string category, string key, float maxDistance = 900f, float maxSeconds = 0f)
	{
		string folder = BasePath + category;
		string fileName = PickVariantFile(folder, key);
		if (fileName is not null)
			PlayStreamAt(context, GD.Load<AudioStream>(folder + "/" + fileName), maxDistance, maxSeconds);
	}

	private const float ClipCutFade = 0.08f;

	private static string PickVariantFile(string folder, string key)
	{
		string[] files = GetFolderFiles(folder);
		List<string> matches = new();
		foreach (string file in files)
		{
			string nameNoExt = Path.GetFileNameWithoutExtension(file);
			string withoutPrefix = LeadingNumberPrefix.Replace(nameNoExt, "");
			if (nameNoExt == key || withoutPrefix == key || IsNumberedVariant(nameNoExt, key))
				matches.Add(file);
		}

		if (matches.Count == 0)
			return null;
		// Never the same variant twice in a row: a repeated grunt or hit is what makes it sound canned.
		string lastKey = folder + "/" + key;
		LastPicked.TryGetValue(lastKey, out string last);
		if (matches.Count > 1 && last is not null)
			matches.Remove(last);
		string pick = matches[Rng.Next(matches.Count)];
		LastPicked[lastKey] = pick;
		return pick;
	}

	private static readonly Dictionary<string, string> LastPicked = new();

	private static bool IsNumberedVariant(string nameNoExt, string key)
	{
		string prefix = key + " ";
		return nameNoExt.StartsWith(prefix) && int.TryParse(nameNoExt[prefix.Length..], out _);
	}

	private static string[] GetFolderFiles(string folder)
	{
		if (FolderCache.TryGetValue(folder, out string[] cached))
			return cached;

		List<string> files = new();
		using DirAccess dir = DirAccess.Open(folder);
		if (dir is not null)
		{
			dir.ListDirBegin();
			for (string name = dir.GetNext(); name != ""; name = dir.GetNext())
			{
				if (!dir.CurrentIsDir() && !name.EndsWith(".import"))
					files.Add(name);
			}

			dir.ListDirEnd();
		}

		string[] result = files.ToArray();
		FolderCache[folder] = result;
		return result;
	}

	private static void PlayStream(Node context, AudioStream stream, float volumeDb = 0f)
	{
		if (stream is null)
			return;

		var player = new AudioStreamPlayer
		{
			Stream = stream,
			VolumeDb = volumeDb,
			PitchScale = RandomPitch(),
			ProcessMode = Node.ProcessModeEnum.Always,
		};
		context.GetTree().CurrentScene.AddChild(player);
		player.Finished += player.QueueFree;
		player.Play();
	}

	private static void PlayStreamAt(Node2D context, AudioStream stream, float maxDistance, float maxSeconds = 0f, float volumeDb = 0f)
	{
		if (stream is null)
			return;

		var player = new AudioStreamPlayer2D
		{
			Stream = stream,
			VolumeDb = volumeDb,
			PitchScale = RandomPitch(),
			ProcessMode = Node.ProcessModeEnum.Always,
			GlobalPosition = context.GlobalPosition,
			MaxDistance = maxDistance,
		};
		context.GetTree().CurrentScene.AddChild(player);
		player.Finished += player.QueueFree;
		player.Play();
		if (maxSeconds > 0f && stream.GetLength() > maxSeconds)
		{
			Tween cut = player.CreateTween();
			cut.TweenInterval(Mathf.Max(0f, maxSeconds - ClipCutFade));
			cut.TweenProperty(player, "volume_db", -60f, ClipCutFade);
			cut.TweenCallback(Callable.From(player.QueueFree));
		}
	}

	private static float RandomPitch() => 1f + ((float)Rng.NextDouble() * 2f - 1f) * PitchVariance;
}
