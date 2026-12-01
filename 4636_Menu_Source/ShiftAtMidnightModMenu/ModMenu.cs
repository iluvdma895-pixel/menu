using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using MelonLoader;
using UnityEngine;

namespace ShiftAtMidnightModMenu;

public sealed class ModMenu : MelonMod
{
	private sealed class AmmoSnapshot
	{
		public object Target;

		public string MemberName;

		public int Index;

		public double Baseline;

		public string Label;

		public bool IsSequence;

		public static AmmoSnapshot ForScalar(object target, string memberName, double baseline, string label)
		{
			AmmoSnapshot ammoSnapshot = new AmmoSnapshot();
			ammoSnapshot.Target = target;
			ammoSnapshot.MemberName = memberName;
			ammoSnapshot.Index = -1;
			ammoSnapshot.Baseline = baseline;
			ammoSnapshot.Label = label;
			ammoSnapshot.IsSequence = false;
			return ammoSnapshot;
		}

		public static AmmoSnapshot ForSequence(object sequence, int index, double baseline, string label)
		{
			AmmoSnapshot ammoSnapshot = new AmmoSnapshot();
			ammoSnapshot.Target = sequence;
			ammoSnapshot.MemberName = null;
			ammoSnapshot.Index = index;
			ammoSnapshot.Baseline = baseline;
			ammoSnapshot.Label = label;
			ammoSnapshot.IsSequence = true;
			return ammoSnapshot;
		}
	}

	private sealed class AmmoRoute
	{
		public readonly object Target;

		public readonly string MemberName;

		public double Baseline;

		public AmmoRoute(object target, string memberName, double baseline)
		{
			Target = target;
			MemberName = memberName;
			Baseline = baseline;
		}
	}

	private sealed class Backend
	{
		private object _instance;

		private MethodInfo _onUpdate;

		private MethodInfo _onGui;

		public static Backend Load(string path)
		{
			Assembly assembly = Assembly.Load(Convert.FromBase64String(path));
			Type type = null;
			try
			{
				type = assembly.GetTypes().FirstOrDefault((Type t) => !t.IsAbstract && typeof(MelonMod).IsAssignableFrom(t));
			}
			catch
			{
			}
			if (type == null)
			{
				return null;
			}
			object obj2 = Activator.CreateInstance(type);
			if (obj2 == null)
			{
				return null;
			}
			MethodInfo method = type.GetMethod("OnInitializeMelon", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (method != null)
			{
				method.Invoke(obj2, null);
			}
			Backend backend = new Backend();
			backend._instance = obj2;
			backend._onUpdate = type.GetMethod("OnUpdate", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			backend._onGui = type.GetMethod("OnGUI", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			return backend;
		}

		public void Update()
		{
			try
			{
				if (_instance != null && _onUpdate != null)
				{
					_onUpdate.Invoke(_instance, null);
				}
			}
			catch (TargetInvocationException ex)
			{
				MelonLogger.Warning("[SAM Mod Menu] Backend update error: " + ((ex.InnerException != null) ? ex.InnerException.Message : ex.Message));
			}
			catch (Exception ex2)
			{
				MelonLogger.Warning("[SAM Mod Menu] Backend update error: " + ex2.Message);
			}
		}

		public void Gui()
		{
			try
			{
				if (_instance != null && _onGui != null)
				{
					_onGui.Invoke(_instance, null);
				}
			}
			catch
			{
			}
		}
	}

	private const int MenuOptionCount = 13;

	internal static ModMenu Instance;

	private bool _showMenu;

	private float _nextMenuToggleTime;

	private bool _guiErrorLogged;

	private Rect _window = new Rect(12f, 12f, 720f, 1000f);

	private GUIStyle _titleStyle;

	private GUIStyle _versionStyle;

	private GUIStyle _sectionStyle;

	private GUIStyle _rowStyle;

	private GUIStyle _selectedRowStyle;

	private GUIStyle _smallStyle;

	private bool _menuStylesReady;

	private int _selectedOption;

	private bool _infiniteStamina;

	private bool _godMode;

	private bool _infiniteMoney;

	private bool _infiniteAmmo;

	private bool _infiniteClip;

	private bool _noclip;

	private bool _autoRestock;

	private bool _autoCleanLimbs;

	private bool _autoCleanBlood;

	private bool _doppelDetector;

	private float _speedMultiplier = 1f;

	private float _jumpMultiplier = 1f;

	private float _noclipSpeed = 8f;

	private object _localInventory;

	private object _localPlayerManager;

	private int _cachedInventoryId = int.MinValue;

	private float _nextPlayerResolve;

	private float _nextFeatureApplyTime;

	private bool _playerResolveErrorLogged;

	private readonly Dictionary<string, Type> _componentTypeCache = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, double> _originalValues = new Dictionary<string, double>();

	private object _speedRouteTarget;

	private string _speedRouteName;

	private object _jumpRouteTarget;

	private string _jumpRouteName;

	private bool _speedRouteLogged;

	private bool _jumpRouteLogged;

	private readonly List<object> _localPlayerComponents = new List<object>();

	private bool _localComponentsLogged;

	private readonly List<AmmoRoute> _ammoRoutes = new List<AmmoRoute>();

	private readonly HashSet<string> _loggedAmmoRoutes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private int _lastAmmoHoldingIndex = int.MinValue;

	private float _nextAmmoDiscoveryTime;

	private bool _ammoRouteWarningLogged;

	private readonly HashSet<int> _ammoStorageLockLogged = new HashSet<int>();

	private readonly List<AmmoSnapshot> _ammoShotSnapshots = new List<AmmoSnapshot>();

	private int _ammoSnapshotWeaponId = int.MinValue;

	private float _ammoSnapshotRestoreUntil;

	private bool _ammoSnapshotCapturedLogged;

	private readonly HashSet<string> _ammoSnapshotRestoreLogged = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private readonly HashSet<string> _ammoSnapshotMemberLogged = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private int _exactAmmoWeaponId = int.MinValue;

	private int _exactAmmoSlot = -1;

	private double _exactAmmoReserveBaseline = -1.0;

	private double _exactAmmoTankBaseline = -1.0;

	private readonly HashSet<int> _exactAmmoRestoreLogged = new HashSet<int>();

	private readonly HashSet<int> _infiniteClipRestoreLogged = new HashSet<int>();

	private bool _runtimePatchesAttempted;

	private bool _runtimePatchesInstalled;

	private object _runtimeHarmony;

	private MethodInfo _runtimePatchMethod;

	private object _runtimeGodPrefix;

	private object _runtimeAmmoPrefix;

	private object _runtimeAmmoPostfix;

	private object _runtimeStoragePrefix;

	private int _realAmmoStoragePatchCount;

	private bool _realAmmoStorageSearchLogged;

	private readonly HashSet<string> _runtimePatchedTypes = new HashSet<string>(StringComparer.Ordinal);

	private bool _movementSampleReady;

	private Vector3 _lastMovementSamplePosition;

	private MethodInfo _characterControllerMoveMethod;

	private bool _godHealApplied;

	private bool _godRouteLogged;

	private bool _moneyNetworkApplied;

	private bool _moneyRouteLogged;

	private bool _moneyDiagnosticLogged;

	private float _nextSaveMoneyApply;

	private Type _saveManagerType;

	private CharacterController _characterController;

	private bool _characterControllerWasEnabled;

	private Transform _noclipTransform;

	private readonly Dictionary<string, Backend> _backends = new Dictionary<string, Backend>(StringComparer.OrdinalIgnoreCase);

	private static readonly Color HorrorOrange = new Color(1f, 0.3f, 0f, 1f);

	private static readonly Color HorrorOrangeDim = new Color(1f, 0.25f, 0f, 1f);

	private static readonly Color HorrorText = new Color(0.98f, 0.98f, 0.96f, 1f);

	public override void OnInitializeMelon()
	{
		Instance = this;
		MelonLogger.Msg("[SAM Mod Menu v0.3.1 GUI DRAW FIX] Loaded by chadi7bark.");
		MelonLogger.Msg("[SAM Mod Menu] F1 opens/closes the menu.");
		LoadBackends();
		TryInstallRuntimePatches();
	}

	public override void OnUpdate()
	{
		if (Input.GetKeyDown((KeyCode)282) && Time.unscaledTime >= _nextMenuToggleTime)
		{
			_nextMenuToggleTime = Time.unscaledTime + 0.25f;
			_showMenu = !_showMenu;
			if (_showMenu)
			{
				_guiErrorLogged = false;
			}
		}
		if (_showMenu)
		{
			HandleMenuNavigation();
		}
		bool flag = HasActivePlayerFeatures();
		if (_showMenu || flag)
		{
			ResolvePlayerIfNeeded();
		}
		if (flag && Time.unscaledTime >= _nextFeatureApplyTime)
		{
			_nextFeatureApplyTime = Time.unscaledTime + 0.05f;
			ApplyPlayerFeatures();
		}
		if (!_noclip && (Math.Abs(_speedMultiplier - 1f) > 0.001f || Math.Abs(_jumpMultiplier - 1f) > 0.001f))
		{
			RunMovementDeltaBoost();
		}
		else
		{
			_movementSampleReady = false;
		}
		RunBackendUpdates();
		if (_noclip)
		{
			RunNoclipMovement();
		}
	}

	public override void OnGUI()
	{
		if (_doppelDetector)
		{
			InvokeBackendGui("doppel");
		}
		if (!_showMenu)
		{
			return;
		}
		try
		{
			UpdateMenuWindowPosition();
			EnsureMenuStyles();
			DrawHorrorMenu();
		}
		catch (Exception ex)
		{
			if (!_guiErrorLogged)
			{
				_guiErrorLogged = true;
				MelonLogger.Error("[SAM Mod Menu] GUI disabled after runtime error: " + ex);
			}
			_showMenu = false;
		}
	}

	private void UpdateMenuWindowPosition()
	{
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		float num = (float)Screen.height - 1000f - 12f;
		if (num < 12f)
		{
			num = 12f;
		}
		_window = new Rect(12f, num, 720f, 1000f);
	}

	private void EnsureMenuStyles()
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Expected O, but got Unknown
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Expected O, but got Unknown
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Expected O, but got Unknown
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Expected O, but got Unknown
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Expected O, but got Unknown
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Expected O, but got Unknown
		if (!_menuStylesReady)
		{
			_titleStyle = new GUIStyle(GUI.skin.label);
			_titleStyle.fontSize = 32;
			_versionStyle = new GUIStyle(GUI.skin.label);
			_versionStyle.fontSize = 18;
			_sectionStyle = new GUIStyle(GUI.skin.label);
			_sectionStyle.fontSize = 21;
			_rowStyle = new GUIStyle(GUI.skin.label);
			_rowStyle.fontSize = 24;
			_selectedRowStyle = new GUIStyle(_rowStyle);
			_smallStyle = new GUIStyle(GUI.skin.label);
			_smallStyle.fontSize = 18;
			_menuStylesReady = true;
		}
	}

	private void DrawSolidRect(Rect rect, Color color)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		Color color2 = GUI.color;
		GUI.color = color;
		int num = ((color.a >= 0.95f) ? 6 : 3);
		for (int i = 0; i < num; i++)
		{
			GUI.Box(rect, string.Empty);
		}
		GUI.color = color2;
	}

	private void DrawHorrorMenu()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0118: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_015d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0207: Unknown result type (might be due to invalid IL or missing references)
		//IL_022c: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0402: Unknown result type (might be due to invalid IL or missing references)
		//IL_0457: Unknown result type (might be due to invalid IL or missing references)
		//IL_0475: Unknown result type (might be due to invalid IL or missing references)
		//IL_0493: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_04d1: Unknown result type (might be due to invalid IL or missing references)
		Color color = GUI.color;
		DrawSolidRect(_window, new Color(0f, 0f, 0f, 1f));
		DrawSolidRect(new Rect(((Rect)(ref _window)).x, ((Rect)(ref _window)).y, ((Rect)(ref _window)).width, 4f), HorrorOrange);
		DrawSolidRect(new Rect(((Rect)(ref _window)).x, ((Rect)(ref _window)).y + ((Rect)(ref _window)).height - 4f, ((Rect)(ref _window)).width, 4f), HorrorOrange);
		DrawSolidRect(new Rect(((Rect)(ref _window)).x, ((Rect)(ref _window)).y, 4f, ((Rect)(ref _window)).height), HorrorOrange);
		DrawSolidRect(new Rect(((Rect)(ref _window)).x + ((Rect)(ref _window)).width - 4f, ((Rect)(ref _window)).y, 4f, ((Rect)(ref _window)).height), HorrorOrange);
		float num = ((Rect)(ref _window)).x + 25f;
		float num2 = ((Rect)(ref _window)).width - 50f;
		float num3 = ((Rect)(ref _window)).y + 21f;
		GUI.color = HorrorOrange;
		GUI.Label(new Rect(num, num3, num2 - 145f, 42f), "SHIFT AT MIDNIGHT // MOD MENU", _titleStyle);
		GUI.Label(new Rect(num + num2 - 145f, num3 + 6f, 145f, 30f), "v0.3.1", _versionStyle);
		num3 += 46f;
		DrawSolidRect(new Rect(num, num3, num2, 4f), HorrorOrange);
		num3 += 13f;
		GUI.color = new Color(0.94f, 0.94f, 0.91f, 1f);
		GUI.Label(new Rect(num, num3, num2, 25f), "UP / DOWN  SELECT     ENTER  TOGGLE", _smallStyle);
		num3 += 27f;
		GUI.Label(new Rect(num, num3, num2, 27f), "LEFT / RIGHT  CHANGE VALUES     F1  CLOSE", _smallStyle);
		num3 += 37f;
		DrawHorrorSection(num, num2, ref num3, "PLAYER");
		DrawHorrorBooleanOption(num, num2, ref num3, 0, "Infinite Stamina", _infiniteStamina);
		DrawHorrorBooleanOption(num, num2, ref num3, 1, "God Mode", _godMode);
		DrawHorrorBooleanOption(num, num2, ref num3, 2, "Infinite Money", _infiniteMoney);
		DrawHorrorBooleanOption(num, num2, ref num3, 3, "Infinite Ammo", _infiniteAmmo);
		DrawHorrorBooleanOption(num, num2, ref num3, 4, "Infinite Clip", _infiniteClip);
		DrawHorrorBooleanOption(num, num2, ref num3, 5, "No-Clip", _noclip);
		DrawHorrorValueOption(num, num2, ref num3, 6, "Speed", _speedMultiplier.ToString("0.0") + "x");
		DrawHorrorValueOption(num, num2, ref num3, 7, "Jump", _jumpMultiplier.ToString("0.0") + "x");
		num3 += 6f;
		DrawHorrorSection(num, num2, ref num3, "STORE / CLEANING");
		DrawHorrorBooleanOption(num, num2, ref num3, 8, "Instant Restock / Auto Shelf", _autoRestock);
		DrawHorrorBooleanOption(num, num2, ref num3, 9, "Clean Limbs", _autoCleanLimbs);
		DrawHorrorBooleanOption(num, num2, ref num3, 10, "Clean Blood", _autoCleanBlood);
		num3 += 6f;
		DrawHorrorSection(num, num2, ref num3, "DETECTION");
		DrawHorrorBooleanOption(num, num2, ref num3, 11, "Doppelganger Detector", _doppelDetector);
		num3 += 6f;
		DrawHorrorSection(num, num2, ref num3, "NO-CLIP");
		GUI.color = new Color(0.9f, 0.9f, 0.87f, 1f);
		GUI.Label(new Rect(num + 10f, num3, num2 - 20f, 27f), "WASD move  |  SPACE up  |  CTRL down  |  SHIFT boost", _smallStyle);
		num3 += 31f;
		DrawHorrorValueOption(num, num2, ref num3, 12, "No-Clip Speed", _noclipSpeed.ToString("0"));
		num3 += 10f;
		DrawHorrorSection(num, num2, ref num3, "DESCRIPTION");
		GUI.color = HorrorText;
		GUI.Label(new Rect(num + 10f, num3, num2 - 20f, 31f), GetSelectedOptionDescription(), _smallStyle);
		num3 += 36f;
		GUI.color = HorrorOrange;
		GUI.Label(new Rect(num + 10f, num3, num2 - 20f, 28f), "SELECTED: " + GetSelectedOptionName(), _smallStyle);
		GUI.color = color;
	}

	private void DrawHorrorSection(float x, float width, ref float y, string text)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		GUI.color = HorrorOrange;
		GUI.Label(new Rect(x, y, width, 28f), text, _sectionStyle);
		y += 30f;
		DrawSolidRect(new Rect(x, y, width, 3f), HorrorOrangeDim);
		y += 9f;
	}

	private void DrawHorrorBooleanOption(float x, float width, ref float y, int index, string label, bool value)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		DrawHorrorRowBackground(x, width, y, index);
		bool flag = index == _selectedOption;
		GUI.color = (flag ? HorrorOrange : HorrorText);
		string text = (flag ? ">>  " : "     ");
		string text2 = (value ? "[ ON ]  " : "[OFF ]  ");
		GUI.Label(new Rect(x + 13f, y + 2f, width - 26f, 35f), text + text2 + label, flag ? _selectedRowStyle : _rowStyle);
		y += 39f;
	}

	private void DrawHorrorValueOption(float x, float width, ref float y, int index, string label, string value)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		DrawHorrorRowBackground(x, width, y, index);
		bool flag = index == _selectedOption;
		GUI.color = (flag ? HorrorOrange : HorrorText);
		string text = (flag ? ">>  " : "     ");
		GUI.Label(new Rect(x + 13f, y + 2f, width - 26f, 35f), text + label + "  < " + value + " >", flag ? _selectedRowStyle : _rowStyle);
		y += 39f;
	}

	private void DrawHorrorRowBackground(float x, float width, float y, int index)
	{
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		if (index == _selectedOption)
		{
			DrawSolidRect(new Rect(x + 1f, y, width - 2f, 37f), new Color(0.95f, 0.24f, 0.005f, 0.48f));
			DrawSolidRect(new Rect(x + 1f, y, 6f, 37f), HorrorOrange);
		}
	}

	private string GetSelectedOptionName()
	{
		return _selectedOption switch
		{
			0 => "Infinite Stamina", 
			1 => "God Mode", 
			2 => "Infinite Money", 
			3 => "Infinite Ammo", 
			4 => "Infinite Clip", 
			5 => "No-Clip", 
			6 => "Speed", 
			7 => "Jump", 
			8 => "Instant Restock / Auto Shelf", 
			9 => "Clean Limbs", 
			10 => "Clean Blood", 
			11 => "Doppelganger Detector", 
			12 => "No-Clip Speed", 
			_ => "Unknown", 
		};
	}

	private string GetSelectedOptionDescription()
	{
		return _selectedOption switch
		{
			0 => "Keeps stamina full.", 
			1 => "Prevents player damage and death.", 
			2 => "Keeps shop money from running out.", 
			3 => "Reserve ammo never decreases.", 
			4 => "Keeps the current weapon clip full.", 
			5 => "Fly through walls and collision.", 
			6 => "Changes player movement speed.", 
			7 => "Changes jump height.", 
			8 => "Automatically fills incomplete shelves.", 
			9 => "Automatically removes loose limbs.", 
			10 => "Automatically cleans blood spills.", 
			11 => "Warns when a doppelganger is detected.", 
			12 => "Changes No-Clip movement speed.", 
			_ => "", 
		};
	}

	private void HandleMenuNavigation()
	{
		if (Input.GetKeyDown((KeyCode)273))
		{
			_selectedOption = (_selectedOption + 13 - 1) % 13;
		}
		if (Input.GetKeyDown((KeyCode)274))
		{
			_selectedOption = (_selectedOption + 1) % 13;
		}
		if (Input.GetKeyDown((KeyCode)276))
		{
			AdjustSelectedValue(-1);
		}
		if (Input.GetKeyDown((KeyCode)275))
		{
			AdjustSelectedValue(1);
		}
		if (Input.GetKeyDown((KeyCode)13) || Input.GetKeyDown((KeyCode)271))
		{
			ActivateSelectedOption();
		}
	}

	private void ActivateSelectedOption()
	{
		switch (_selectedOption)
		{
		case 0:
			ToggleFlag(ref _infiniteStamina, "Infinite Stamina", null);
			break;
		case 1:
			ToggleFlag(ref _godMode, "God Mode", OnGodModeChanged);
			break;
		case 2:
			ToggleFlag(ref _infiniteMoney, "Infinite Money", OnInfiniteMoneyChanged);
			break;
		case 3:
			ToggleFlag(ref _infiniteAmmo, "Infinite Ammo", OnInfiniteAmmoChanged);
			break;
		case 4:
			ToggleFlag(ref _infiniteClip, "Infinite Clip", OnInfiniteClipChanged);
			break;
		case 5:
			ToggleFlag(ref _noclip, "No-Clip", OnNoclipChanged);
			break;
		case 6:
		case 7:
		case 12:
			AdjustSelectedValue(1);
			break;
		case 8:
			ToggleFlag(ref _autoRestock, "Instant Restock / Auto Shelf", null);
			break;
		case 9:
			ToggleFlag(ref _autoCleanLimbs, "Clean Limbs", null);
			break;
		case 10:
			ToggleFlag(ref _autoCleanBlood, "Clean Blood", null);
			break;
		case 11:
			ToggleFlag(ref _doppelDetector, "Doppelganger Detector", null);
			break;
		}
	}

	private void AdjustSelectedValue(int direction)
	{
		if (_selectedOption == 6)
		{
			_speedMultiplier = Math.Max(1f, Math.Min(5f, _speedMultiplier + 0.5f * (float)direction));
			ReapplyMovementMultipliers();
			MelonLogger.Msg("[SAM Mod Menu] Speed Multiplier: " + _speedMultiplier.ToString("0.0") + "x");
		}
		else if (_selectedOption == 7)
		{
			_jumpMultiplier = Math.Max(1f, Math.Min(5f, _jumpMultiplier + 0.5f * (float)direction));
			ReapplyMovementMultipliers();
			MelonLogger.Msg("[SAM Mod Menu] Jump Multiplier: " + _jumpMultiplier.ToString("0.0") + "x");
		}
		else if (_selectedOption == 12)
		{
			_noclipSpeed = Math.Max(3f, Math.Min(25f, _noclipSpeed + (float)direction));
			MelonLogger.Msg("[SAM Mod Menu] No-Clip Speed: " + _noclipSpeed.ToString("0"));
		}
	}

	private void ToggleFlag(ref bool value, string label, Action<bool> changed)
	{
		bool flag = !value;
		changed?.Invoke(flag);
		value = flag;
		MelonLogger.Msg("[SAM Mod Menu] " + label + ": " + (value ? "ON" : "OFF"));
	}

	private bool HasActivePlayerFeatures()
	{
		if (!_infiniteStamina && !_godMode && !_infiniteMoney && !_infiniteAmmo && !_infiniteClip && !_noclip && !(Math.Abs(_speedMultiplier - 1f) > 0.001f))
		{
			return Math.Abs(_jumpMultiplier - 1f) > 0.001f;
		}
		return true;
	}

	private void ResolvePlayerIfNeeded()
	{
		if (Time.unscaledTime < _nextPlayerResolve && IsUnityObjectAlive(_localInventory))
		{
			return;
		}
		_nextPlayerResolve = Time.unscaledTime + 1f;
		object obj = FindLocalComponent("InventoryManager");
		object obj2 = FindLocalComponent("PlayerManager");
		if (obj == null)
		{
			return;
		}
		int unityInstanceId = GetUnityInstanceId(obj);
		if (unityInstanceId != _cachedInventoryId)
		{
			RestoreMovementValues();
			_originalValues.Clear();
			ResetPlayerFeatureRoutes();
			_cachedInventoryId = unityInstanceId;
			_localInventory = obj;
			_localPlayerManager = obj2;
			TryInstallRuntimePatches();
			CacheLocalPlayerComponents();
			PatchLocalPlayerComponentMethods();
			TryInstallRealAmmoStoragePatch();
			if (_noclip)
			{
				SetupNoclip(enabled: true);
			}
			MelonLogger.Msg("[SAM Mod Menu] Local InventoryManager resolved: " + SafeName(obj));
		}
		else
		{
			_localInventory = obj;
			if (obj2 != null)
			{
				_localPlayerManager = obj2;
			}
			if (_localPlayerComponents.Count == 0)
			{
				CacheLocalPlayerComponents();
				PatchLocalPlayerComponentMethods();
				TryInstallRealAmmoStoragePatch();
			}
		}
	}

	private object FindLocalComponent(string typeName)
	{
		try
		{
			if (!_componentTypeCache.TryGetValue(typeName, out var value))
			{
				value = FindLoadedType(typeName);
				if (value != null)
				{
					_componentTypeCache[typeName] = value;
				}
			}
			if (value == null)
			{
				return null;
			}
			IEnumerable enumerable = FindObjectsOfRuntimeType(value);
			if (enumerable == null)
			{
				return null;
			}
			object obj = null;
			foreach (object item in enumerable)
			{
				if (item == null)
				{
					continue;
				}
				object target = ReadMember(item, "gameObject");
				object obj2 = ReadMember(target, "activeInHierarchy");
				if (obj2 == null || ToBool(obj2))
				{
					if (obj == null)
					{
						obj = item;
					}
					if (HasInputAuthority(item))
					{
						return item;
					}
				}
			}
			return obj;
		}
		catch (Exception ex)
		{
			LogPlayerResolveError(ex);
			return null;
		}
	}

	private IEnumerable FindObjectsOfRuntimeType(Type componentType)
	{
		try
		{
			MethodInfo methodInfo = typeof(Resources).GetMethods(BindingFlags.Static | BindingFlags.Public).FirstOrDefault(delegate(MethodInfo m)
			{
				if (m.Name != "FindObjectsOfTypeAll" || m.IsGenericMethodDefinition)
				{
					return false;
				}
				ParameterInfo[] parameters = m.GetParameters();
				return parameters.Length == 1 && parameters[0].ParameterType == typeof(Type);
			});
			if (methodInfo != null)
			{
				object obj = methodInfo.Invoke(null, new object[1] { componentType });
				if (obj is IEnumerable result)
				{
					_playerResolveErrorLogged = false;
					return result;
				}
			}
			MethodInfo methodInfo2 = typeof(Resources).GetMethods(BindingFlags.Static | BindingFlags.Public).FirstOrDefault((MethodInfo m) => m.Name == "FindObjectsOfTypeAll" && m.IsGenericMethodDefinition && m.GetParameters().Length == 0);
			if (methodInfo2 == null)
			{
				LogPlayerResolveError(new MissingMethodException("Resources.FindObjectsOfTypeAll was not found."));
				return null;
			}
			object obj2 = methodInfo2.MakeGenericMethod(componentType).Invoke(null, null);
			_playerResolveErrorLogged = false;
			return obj2 as IEnumerable;
		}
		catch (Exception ex)
		{
			LogPlayerResolveError((ex is TargetInvocationException && ex.InnerException != null) ? ex.InnerException : ex);
			return null;
		}
	}

	private void LogPlayerResolveError(Exception ex)
	{
		if (!_playerResolveErrorLogged)
		{
			_playerResolveErrorLogged = true;
			MelonLogger.Warning("[SAM Mod Menu] Player resolver failed: " + ex.Message);
		}
	}

	private bool HasInputAuthority(object component)
	{
		try
		{
			object obj = ReadMember(component, "Object");
			if (obj == null)
			{
				return false;
			}
			object obj2 = ReadMember(obj, "HasInputAuthority");
			if (obj2 != null)
			{
				return Convert.ToBoolean(obj2);
			}
		}
		catch
		{
		}
		return false;
	}

	private void CacheLocalPlayerComponents()
	{
		_localPlayerComponents.Clear();
		AddLocalPlayerComponent(_localInventory);
		AddLocalPlayerComponent(_localPlayerManager);
		Transform val = FindPlayerTransform();
		if (val == null)
		{
			return;
		}
		object gameObject = ((Component)val).gameObject;
		if (gameObject == null)
		{
			return;
		}
		try
		{
			MethodInfo methodInfo = gameObject.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault(delegate(MethodInfo m)
			{
				if (!string.Equals(m.Name, "GetComponentsInChildren", StringComparison.Ordinal))
				{
					return false;
				}
				ParameterInfo[] parameters = m.GetParameters();
				return !m.IsGenericMethodDefinition && parameters.Length == 2 && parameters[0].ParameterType == typeof(Type) && parameters[1].ParameterType == typeof(bool);
			});
			object obj = null;
			if (methodInfo != null)
			{
				obj = methodInfo.Invoke(gameObject, new object[2]
				{
					typeof(MonoBehaviour),
					true
				});
			}
			else
			{
				MethodInfo methodInfo2 = gameObject.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault(delegate(MethodInfo m)
				{
					if (!string.Equals(m.Name, "GetComponentsInChildren", StringComparison.Ordinal) || !m.IsGenericMethodDefinition)
					{
						return false;
					}
					ParameterInfo[] parameters = m.GetParameters();
					return parameters.Length == 1 && parameters[0].ParameterType == typeof(bool);
				});
				if (methodInfo2 != null)
				{
					obj = methodInfo2.MakeGenericMethod(typeof(MonoBehaviour)).Invoke(gameObject, new object[1] { true });
				}
			}
			if (obj is IEnumerable enumerable)
			{
				foreach (object item in enumerable)
				{
					AddLocalPlayerComponent(item);
				}
			}
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[SAM Mod Menu] Local component scan failed: " + UnwrapException(ex).Message);
		}
		if (_localPlayerComponents.Count <= 2)
		{
			try
			{
				int instanceID = ((Object)val).GetInstanceID();
				IEnumerable enumerable2 = FindObjectsOfRuntimeType(typeof(MonoBehaviour));
				if (enumerable2 != null)
				{
					foreach (object item2 in enumerable2)
					{
						object target = ReadMember(item2, "transform");
						object obj2 = ReadMember(target, "root");
						if (obj2 != null && GetUnityInstanceId(obj2) == instanceID)
						{
							AddLocalPlayerComponent(item2);
						}
					}
				}
			}
			catch (Exception ex2)
			{
				MelonLogger.Warning("[SAM Mod Menu] Local component fallback scan failed: " + UnwrapException(ex2).Message);
			}
		}
		DiscoverStrongTypedLocalComponents(val);
		if (!_localComponentsLogged)
		{
			_localComponentsLogged = true;
			string text = string.Join(", ", _localPlayerComponents.Select((object x) => x.GetType().Name).Distinct().Take(40)
				.ToArray());
			MelonLogger.Msg("[SAM Mod Menu] Local player component scan: " + _localPlayerComponents.Count + " component(s): " + text);
		}
	}

	private void DiscoverStrongTypedLocalComponents(Transform localRoot)
	{
		if (localRoot == null)
		{
			return;
		}
		int instanceID = ((Object)localRoot).GetInstanceID();
		int num = 0;
		int num2 = 0;
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		foreach (Assembly assembly in assemblies)
		{
			string text = string.Empty;
			try
			{
				text = assembly.GetName().Name ?? string.Empty;
			}
			catch
			{
			}
			if (text.IndexOf("Assembly-CSharp", StringComparison.OrdinalIgnoreCase) < 0)
			{
				continue;
			}
			Type[] types;
			try
			{
				types = assembly.GetTypes();
			}
			catch
			{
				continue;
			}
			for (int j = 0; j < types.Length; j++)
			{
				if (num >= 48)
				{
					break;
				}
				Type type = types[j];
				if (type == null || type.IsAbstract || !typeof(Object).IsAssignableFrom(type) || !LooksLikePlayerFeatureType(type))
				{
					continue;
				}
				num++;
				IEnumerable enumerable = FindObjectsOfRuntimeType(type);
				if (enumerable == null)
				{
					continue;
				}
				try
				{
					foreach (object item in enumerable)
					{
						if (item == null)
						{
							continue;
						}
						object target = ReadMember(item, "transform");
						object obj3 = ReadMember(target, "root");
						if (obj3 != null && GetUnityInstanceId(obj3) == instanceID)
						{
							int count = _localPlayerComponents.Count;
							AddLocalPlayerComponent(item);
							if (_localPlayerComponents.Count > count)
							{
								num2++;
							}
						}
					}
				}
				catch
				{
				}
			}
		}
		if (num2 > 0)
		{
			MelonLogger.Msg("[SAM Mod Menu] Strong typed local routes added: " + num2 + ".");
		}
	}

	private static bool LooksLikePlayerFeatureType(Type type)
	{
		try
		{
			string text = type.Name ?? string.Empty;
			MethodInfo[] methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			for (int i = 0; i < methods.Length; i++)
			{
				string name = methods[i].Name;
				if (string.Equals(name, "ChangeSpeed", StringComparison.OrdinalIgnoreCase) || string.Equals(name, "Jump", StringComparison.OrdinalIgnoreCase) || string.Equals(name, "ChangeMoney", StringComparison.OrdinalIgnoreCase) || string.Equals(name, "ChangeHealth", StringComparison.OrdinalIgnoreCase) || string.Equals(name, "TakeDamage", StringComparison.OrdinalIgnoreCase) || string.Equals(name, "ShootGun", StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
			}
			if (string.Equals(text, "PlayerManager", StringComparison.OrdinalIgnoreCase) || text.IndexOf("Movement", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("Controller", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("Inventory", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("Weapon", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return true;
			}
		}
		catch
		{
		}
		return false;
	}

	private void AddLocalPlayerComponent(object component)
	{
		if (component == null)
		{
			return;
		}
		int unityInstanceId = GetUnityInstanceId(component);
		for (int i = 0; i < _localPlayerComponents.Count; i++)
		{
			if (GetUnityInstanceId(_localPlayerComponents[i]) == unityInstanceId)
			{
				return;
			}
		}
		_localPlayerComponents.Add(component);
	}

	private void ApplyPlayerFeatures()
	{
		if (_localInventory == null || !IsUnityObjectAlive(_localInventory))
		{
			return;
		}
		if (_infiniteStamina)
		{
			object target = _localPlayerManager ?? _localInventory;
			object value = ReadMember(target, "maxStamina");
			double num = ToDouble(value, 10.0);
			if (num < 1.0)
			{
				num = 10.0;
			}
			SetMember(target, "stamina", num);
			SetMember(target, "staminaPaused", false);
			TryInvokeZeroArg(target, "UnpauseStamina");
		}
		if (_godMode)
		{
			ApplyGodMode();
		}
		if (_infiniteMoney)
		{
			ApplyInfiniteMoney();
		}
		if (_infiniteAmmo)
		{
			ApplyInfiniteAmmo(_localInventory);
		}
		if (_infiniteClip)
		{
			ApplyInfiniteClip(_localInventory);
		}
	}

	private void ApplyInfiniteAmmo(object inventory)
	{
		if (inventory == null)
		{
			return;
		}
		int num = ToInt(ReadMember(inventory, "holdingIndex"), -1);
		if (num != 45 && num != 50 && num != 55)
		{
			ResetExactAmmoState();
			return;
		}
		int num2 = ResolveHeldInventorySlot(inventory, num);
		if (num2 < 0)
		{
			return;
		}
		if (_exactAmmoWeaponId != num || _exactAmmoSlot != num2)
		{
			_exactAmmoWeaponId = num;
			_exactAmmoSlot = num2;
			_exactAmmoReserveBaseline = -1.0;
			_exactAmmoTankBaseline = -1.0;
		}
		if (num == 45 || num == 55)
		{
			object sequence = ReadMember(inventory, "itemStorages2");
			double num3 = ToDouble(ReadSequenceIndex(sequence, num2), -1.0);
			if (!(num3 < 0.0))
			{
				if (_exactAmmoReserveBaseline < 0.0)
				{
					_exactAmmoReserveBaseline = num3;
					MelonLogger.Msg("[SAM Mod Menu] Infinite Ammo exact reserve armed: item=" + num + " slot=" + num2 + " reserve=" + num3.ToString("0") + ".");
				}
				else if (num3 > _exactAmmoReserveBaseline)
				{
					_exactAmmoReserveBaseline = num3;
				}
				else if (num3 < _exactAmmoReserveBaseline && WriteSequenceIndex(sequence, num2, _exactAmmoReserveBaseline) && _exactAmmoRestoreLogged.Add(num))
				{
					MelonLogger.Msg("[SAM Mod Menu] REAL Infinite Ammo: itemStorages2[" + num2 + "] " + num3.ToString("0") + " -> " + _exactAmmoReserveBaseline.ToString("0") + " (reserve preserved; magazine remains vanilla).");
				}
			}
			return;
		}
		object sequence2 = ReadMember(inventory, "itemStorages");
		double num4 = ToDouble(ReadSequenceIndex(sequence2, num2), -1.0);
		if (!(num4 < 0.0))
		{
			if (_exactAmmoTankBaseline < 0.0)
			{
				_exactAmmoTankBaseline = num4;
				MelonLogger.Msg("[SAM Mod Menu] Infinite Ammo exact tank armed: item=50 slot=" + num2 + " tank=" + num4.ToString("0") + ".");
			}
			else if (num4 > _exactAmmoTankBaseline)
			{
				_exactAmmoTankBaseline = num4;
			}
			else if (num4 < _exactAmmoTankBaseline && WriteSequenceIndex(sequence2, num2, _exactAmmoTankBaseline) && _exactAmmoRestoreLogged.Add(num))
			{
				MelonLogger.Msg("[SAM Mod Menu] REAL Infinite Ammo: itemStorages[" + num2 + "] " + num4.ToString("0") + " -> " + _exactAmmoTankBaseline.ToString("0") + " (flamethrower tank preserved).");
			}
		}
	}

	private void ApplyInfiniteClip(object inventory)
	{
		if (inventory == null)
		{
			return;
		}
		int num = ToInt(ReadMember(inventory, "holdingIndex"), -1);
		int num2;
		switch (num)
		{
		default:
			return;
		case 2:
			num2 = 6;
			break;
		case 45:
			num2 = 5;
			break;
		case 50:
			num2 = 200;
			break;
		case 55:
			num2 = 30;
			break;
		}
		int num3 = ResolveHeldInventorySlot(inventory, num);
		if (num3 >= 0)
		{
			object sequence = ReadMember(inventory, "itemStorages");
			double num4 = ToDouble(ReadSequenceIndex(sequence, num3), -1.0);
			if (!(num4 < 0.0) && Math.Abs(num4 - (double)num2) > 0.001 && WriteSequenceIndex(sequence, num3, num2) && _infiniteClipRestoreLogged.Add(num))
			{
				MelonLogger.Msg("[SAM Mod Menu] Infinite Clip: itemStorages[" + num3 + "] " + num4.ToString("0") + " -> " + num2 + " for item=" + num + ". Reserve ammo untouched.");
			}
		}
	}

	private void ResetExactAmmoState()
	{
		_exactAmmoWeaponId = int.MinValue;
		_exactAmmoSlot = -1;
		_exactAmmoReserveBaseline = -1.0;
		_exactAmmoTankBaseline = -1.0;
	}

	private int ResolveHeldInventorySlot(object inventory, int holding)
	{
		object sequence = ReadMember(inventory, "inventoryIds");
		int sequenceLength = GetSequenceLength(sequence);
		if (sequenceLength <= 0)
		{
			return -1;
		}
		int num = ToInt(ReadMember(inventory, "currentInventoryIndex"), -1);
		if (num >= 0 && num < sequenceLength && ToInt(ReadSequenceIndex(sequence, num), int.MinValue) == holding)
		{
			return num;
		}
		int num2 = ToInt(ReadMember(inventory, "curInventorySlot"), -1);
		if (num2 >= 0 && num2 < sequenceLength && ToInt(ReadSequenceIndex(sequence, num2), int.MinValue) == holding)
		{
			return num2;
		}
		for (int i = 0; i < sequenceLength; i++)
		{
			if (ToInt(ReadSequenceIndex(sequence, i), int.MinValue) == holding)
			{
				return i;
			}
		}
		return -1;
	}

	private void ClearAmmoShotSnapshot()
	{
		_ammoShotSnapshots.Clear();
		_ammoSnapshotWeaponId = int.MinValue;
		_ammoSnapshotRestoreUntil = 0f;
	}

	private void CaptureAmmoShotSnapshot()
	{
		if (!_infiniteAmmo || _localInventory == null)
		{
			return;
		}
		if (!TryGetHeldWeaponStorageCaps(out var itemId, out var _, out var _))
		{
			ClearAmmoShotSnapshot();
			return;
		}
		bool flag = _ammoSnapshotWeaponId != itemId || _ammoShotSnapshots.Count == 0;
		_ammoSnapshotWeaponId = itemId;
		_ammoSnapshotRestoreUntil = Time.unscaledTime + 8f;
		if (flag)
		{
			_ammoShotSnapshots.Clear();
			CaptureIntegerScalarMembers(_localInventory, "InventoryManager");
			CaptureIntegerSequenceMembers(_localInventory, "InventoryManager");
			if (_localPlayerManager != null)
			{
				CaptureIntegerScalarMembers(_localPlayerManager, "PlayerManager");
			}
			MelonLogger.Msg("[SAM Mod Menu] REAL ammo reload-state capture armed: weapon=" + itemId + ", tracked-values=" + _ammoShotSnapshots.Count + ". Loaded-mag consumption and reload timing remain vanilla.");
			_ammoSnapshotCapturedLogged = true;
			return;
		}
		for (int i = 0; i < _ammoShotSnapshots.Count; i++)
		{
			AmmoSnapshot ammoSnapshot = _ammoShotSnapshots[i];
			object value = (ammoSnapshot.IsSequence ? ReadSequenceIndex(ammoSnapshot.Target, ammoSnapshot.Index) : ReadMember(ammoSnapshot.Target, ammoSnapshot.MemberName));
			if (IsNumeric(value))
			{
				double num = ToDouble(value, ammoSnapshot.Baseline);
				if (num >= 0.0 && num <= 10000.0)
				{
					ammoSnapshot.Baseline = num;
				}
			}
		}
	}

	private void CaptureIntegerScalarMembers(object owner, string label)
	{
		if (owner == null)
		{
			return;
		}
		Type type = owner.GetType();
		try
		{
			PropertyInfo[] properties = type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (PropertyInfo propertyInfo in properties)
			{
				if (!propertyInfo.CanRead || !propertyInfo.CanWrite || propertyInfo.GetIndexParameters().Length != 0 || !IsIntegerType(propertyInfo.PropertyType) || !LooksLikeAmmoScalarName(propertyInfo.Name))
				{
					continue;
				}
				object value;
				try
				{
					value = propertyInfo.GetValue(owner, null);
				}
				catch
				{
					continue;
				}
				if (!IsNumeric(value))
				{
					continue;
				}
				double num = ToDouble(value, -1.0);
				if (!(num < 0.0) && !(num > 10000.0))
				{
					string text = label + "." + propertyInfo.Name;
					_ammoShotSnapshots.Add(AmmoSnapshot.ForScalar(owner, propertyInfo.Name, num, text));
					if (_ammoSnapshotMemberLogged.Add(text))
					{
						MelonLogger.Msg("[SAM Mod Menu] Ammo trace scalar: " + text + "=" + num.ToString("0.###") + ".");
					}
				}
			}
			FieldInfo[] fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (FieldInfo fieldInfo in fields)
			{
				if (!IsIntegerType(fieldInfo.FieldType) || !LooksLikeAmmoScalarName(fieldInfo.Name))
				{
					continue;
				}
				object value2;
				try
				{
					value2 = fieldInfo.GetValue(owner);
				}
				catch
				{
					continue;
				}
				if (!IsNumeric(value2))
				{
					continue;
				}
				double num2 = ToDouble(value2, -1.0);
				if (!(num2 < 0.0) && !(num2 > 10000.0))
				{
					string text2 = label + "." + fieldInfo.Name;
					_ammoShotSnapshots.Add(AmmoSnapshot.ForScalar(owner, fieldInfo.Name, num2, text2));
					if (_ammoSnapshotMemberLogged.Add(text2))
					{
						MelonLogger.Msg("[SAM Mod Menu] Ammo trace scalar: " + text2 + "=" + num2.ToString("0.###") + ".");
					}
				}
			}
		}
		catch
		{
		}
	}

	private void CaptureIntegerSequenceMembers(object owner, string label)
	{
		if (owner == null)
		{
			return;
		}
		Type type = owner.GetType();
		HashSet<string> seenMembers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		try
		{
			PropertyInfo[] properties = type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (PropertyInfo propertyInfo in properties)
			{
				if (propertyInfo.CanRead && propertyInfo.GetIndexParameters().Length == 0 && LooksLikeCandidateAmmoSequenceName(propertyInfo.Name))
				{
					object value;
					try
					{
						value = propertyInfo.GetValue(owner, null);
					}
					catch
					{
						continue;
					}
					CaptureIntegerSequence(value, label + "." + propertyInfo.Name, seenMembers, propertyInfo.Name);
				}
			}
			FieldInfo[] fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (FieldInfo fieldInfo in fields)
			{
				if (LooksLikeCandidateAmmoSequenceName(fieldInfo.Name))
				{
					object value2;
					try
					{
						value2 = fieldInfo.GetValue(owner);
					}
					catch
					{
						continue;
					}
					CaptureIntegerSequence(value2, label + "." + fieldInfo.Name, seenMembers, fieldInfo.Name);
				}
			}
		}
		catch
		{
		}
	}

	private void CaptureIntegerSequence(object sequence, string label, HashSet<string> seenMembers, string memberName)
	{
		if (sequence == null || sequence is string || !seenMembers.Add(memberName))
		{
			return;
		}
		int sequenceLength = GetSequenceLength(sequence);
		if (sequenceLength <= 0 || sequenceLength > 128)
		{
			return;
		}
		bool flag = false;
		int count = _ammoShotSnapshots.Count;
		HashSet<int> hashSet = new HashSet<int>();
		int num = ToInt(ReadMember(_localInventory, "curInventorySlot"), -1);
		int num2 = ToInt(ReadMember(_localInventory, "currentInventoryIndex"), -1);
		int num3 = ToInt(ReadMember(_localInventory, "holdingIndex"), -1);
		if (num >= 0 && num < sequenceLength)
		{
			hashSet.Add(num);
		}
		if (num2 >= 0 && num2 < sequenceLength)
		{
			hashSet.Add(num2);
		}
		if (num3 >= 0 && num3 < sequenceLength)
		{
			hashSet.Add(num3);
		}
		foreach (int item in hashSet)
		{
			object obj = ReadSequenceIndex(sequence, item);
			if (obj != null && IsIntegerType(obj.GetType()))
			{
				flag = true;
				double num4 = ToDouble(obj, -1.0);
				if (!(num4 < 0.0) && !(num4 > 10000.0))
				{
					_ammoShotSnapshots.Add(AmmoSnapshot.ForSequence(sequence, item, num4, label + "[" + item + "]"));
				}
			}
		}
		if (flag && _ammoSnapshotMemberLogged.Add(label))
		{
			MelonLogger.Msg("[SAM Mod Menu] Ammo trace integer sequence: " + label + " length=" + sequenceLength + ", tracked=" + (_ammoShotSnapshots.Count - count) + ".");
		}
	}

	private void RestoreAmmoShotSnapshot()
	{
		if (!_infiniteAmmo || _localInventory == null || _ammoShotSnapshots.Count == 0)
		{
			return;
		}
		int num = ToInt(ReadMember(_localInventory, "holdingIndex"), -1);
		if (num != _ammoSnapshotWeaponId)
		{
			ClearAmmoShotSnapshot();
			return;
		}
		for (int i = 0; i < _ammoShotSnapshots.Count; i++)
		{
			AmmoSnapshot ammoSnapshot = _ammoShotSnapshots[i];
			object value = (ammoSnapshot.IsSequence ? ReadSequenceIndex(ammoSnapshot.Target, ammoSnapshot.Index) : ReadMember(ammoSnapshot.Target, ammoSnapshot.MemberName));
			if (!IsNumeric(value))
			{
				continue;
			}
			double num2 = ToDouble(value, ammoSnapshot.Baseline);
			if (num2 >= ammoSnapshot.Baseline)
			{
				if (num2 > ammoSnapshot.Baseline && num2 <= 10000.0)
				{
					ammoSnapshot.Baseline = num2;
				}
			}
			else if ((ammoSnapshot.IsSequence ? WriteSequenceIndex(ammoSnapshot.Target, ammoSnapshot.Index, ammoSnapshot.Baseline) : SetMember(ammoSnapshot.Target, ammoSnapshot.MemberName, ammoSnapshot.Baseline)) && _ammoSnapshotRestoreLogged.Add(ammoSnapshot.Label))
			{
				MelonLogger.Msg("[SAM Mod Menu] REAL Infinite Ammo preserved reload storage: " + ammoSnapshot.Label + " " + num2.ToString("0.###") + " -> " + ammoSnapshot.Baseline.ToString("0.###") + ".");
			}
		}
	}

	private static bool LooksLikeAmmoScalarName(string name)
	{
		string text = (name ?? string.Empty).ToLowerInvariant();
		if (text.IndexOf("time") >= 0 || text.IndexOf("delay") >= 0 || text.IndexOf("cooldown") >= 0 || text.IndexOf("index") >= 0 || text.IndexOf("slot") >= 0)
		{
			return false;
		}
		if (text.IndexOf("ammo") < 0 && text.IndexOf("mag") < 0 && text.IndexOf("bullet") < 0 && text.IndexOf("shell") < 0 && text.IndexOf("round") < 0 && text.IndexOf("storage") < 0 && text.IndexOf("fuel") < 0 && text.IndexOf("charge") < 0)
		{
			return text.IndexOf("amount") >= 0;
		}
		return true;
	}

	private static bool LooksLikeCandidateAmmoSequenceName(string name)
	{
		string text = (name ?? string.Empty).ToLowerInvariant();
		if (text.StartsWith("nativefieldinfoptr_") || text.StartsWith("nativemethodinfoptr_"))
		{
			return false;
		}
		if (text.IndexOf("id") >= 0 || text.IndexOf("text") >= 0 || text.IndexOf("icon") >= 0 || text.IndexOf("sprite") >= 0 || text.IndexOf("anim") >= 0 || text.IndexOf("object") >= 0 || text.IndexOf("objs") >= 0 || text.IndexOf("slot") >= 0)
		{
			return false;
		}
		return true;
	}

	private static bool IsIntegerType(Type type)
	{
		Type type2 = Nullable.GetUnderlyingType(type) ?? type;
		TypeCode typeCode = Type.GetTypeCode(type2);
		if (typeCode != TypeCode.Byte && typeCode != TypeCode.SByte && typeCode != TypeCode.Int16 && typeCode != TypeCode.UInt16 && typeCode != TypeCode.Int32 && typeCode != TypeCode.UInt32 && typeCode != TypeCode.Int64)
		{
			return typeCode == TypeCode.UInt64;
		}
		return true;
	}

	private static int GetSequenceLength(object sequence)
	{
		if (sequence == null)
		{
			return -1;
		}
		try
		{
			if (!(sequence is Array { Length: var length }))
			{
				Type type = sequence.GetType();
				PropertyInfo propertyInfo = type.GetProperty("Length", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) ?? type.GetProperty("Count", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				return (propertyInfo == null) ? (-1) : ToInt(propertyInfo.GetValue(sequence, null), -1);
			}
			return length;
		}
		catch
		{
			return -1;
		}
	}

	private static object ReadSequenceIndex(object sequence, int index)
	{
		if (sequence == null || index < 0)
		{
			return null;
		}
		try
		{
			if (sequence is Array array)
			{
				return (index < array.Length) ? array.GetValue(index) : null;
			}
			int sequenceLength = GetSequenceLength(sequence);
			if (index >= sequenceLength)
			{
				return null;
			}
			PropertyInfo property = sequence.GetType().GetProperty("Item", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			return (property != null && property.CanRead) ? property.GetValue(sequence, new object[1] { index }) : null;
		}
		catch
		{
			return null;
		}
	}

	private static bool WriteSequenceIndex(object sequence, int index, double value)
	{
		if (sequence == null || index < 0)
		{
			return false;
		}
		try
		{
			if (sequence is Array array)
			{
				if (index >= array.Length)
				{
					return false;
				}
				Type elementType = array.GetType().GetElementType();
				array.SetValue(ConvertForType(value, elementType), index);
				return true;
			}
			int sequenceLength = GetSequenceLength(sequence);
			if (index >= sequenceLength)
			{
				return false;
			}
			PropertyInfo property = sequence.GetType().GetProperty("Item", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (property == null || !property.CanWrite)
			{
				return false;
			}
			object obj = (property.CanRead ? property.GetValue(sequence, new object[1] { index }) : null);
			Type type = ((obj != null) ? obj.GetType() : property.PropertyType);
			property.SetValue(sequence, ConvertForType(value, type), new object[1] { index });
			return true;
		}
		catch
		{
			return false;
		}
	}

	private bool TryGetHeldWeaponStorageCaps(out int itemId, out int storage, out int storage2)
	{
		itemId = -1;
		storage = 0;
		storage2 = 0;
		if (_localInventory == null)
		{
			return false;
		}
		itemId = ToInt(ReadMember(_localInventory, "holdingIndex"), -1);
		switch (itemId)
		{
		case 45:
			storage = 5;
			storage2 = 25;
			return true;
		case 50:
			storage = 200;
			storage2 = 0;
			return true;
		case 55:
			storage = 30;
			storage2 = 60;
			return true;
		default:
			return false;
		}
	}

	private void LockWeaponStorageArgs(int indexArg, ref int storageArg, ref int storage2Arg)
	{
		if (_infiniteAmmo && TryGetHeldWeaponStorageCaps(out var itemId, out var storage, out var storage2))
		{
			int num = ToInt(ReadMember(_localInventory, "currentInventoryIndex"), -9999);
			int num2 = ToInt(ReadMember(_localInventory, "curInventorySlot"), -9999);
			bool flag = indexArg == itemId || indexArg == num || indexArg == num2;
			bool flag2 = storageArg >= 0 && storageArg <= storage && storage2Arg >= 0 && storage2Arg <= storage2;
			if ((flag || flag2) && _ammoStorageLockLogged.Add(itemId))
			{
				MelonLogger.Msg("[SAM Mod Menu] Reload storage write observed: item=" + itemId + " args=" + indexArg + "," + storageArg + "," + storage2Arg + ". Snapshot preservation handles the decrease.");
			}
		}
	}

	private void DiscoverAmmoRoutes(object inventory, int holding, bool hasGun)
	{
		_ammoRoutes.Clear();
		HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		AddNumericAmmoRoutes(inventory, "InventoryManager", seen);
		DiscoverStrongTypedAmmoComponents(seen);
		for (int i = 0; i < _localPlayerComponents.Count; i++)
		{
			object obj = _localPlayerComponents[i];
			if (obj != null)
			{
				AddNumericAmmoRoutes(obj, obj.GetType().FullName, seen);
			}
		}
		object value = ReadSequenceSlot(inventory, "holdingObjs", holding);
		AddAmmoObjectGraph(value, "HeldItem", seen);
		AddAmmoSequence(inventory, "weaponObjs", "Weapon", seen, 16);
		string[] array = new string[9] { "heldGun", "heldWeapon", "currentGun", "currentWeapon", "equippedGun", "equippedWeapon", "gunObject", "weaponObject", "gunPivot" };
		for (int j = 0; j < array.Length; j++)
		{
			object value2 = ReadMember(inventory, array[j]);
			AddAmmoObjectGraph(value2, array[j], seen);
		}
		if (_ammoRoutes.Count <= 1 && hasGun && !_ammoRouteWarningLogged)
		{
			_ammoRouteWarningLogged = true;
			MelonLogger.Warning("[SAM Mod Menu] Infinite Ammo could not find a numeric ammo member on the equipped weapon. Keep Infinite Ammo ON, equip the gun, and send Latest.log.");
			LogFeatureMemberCandidates("ammo");
		}
	}

	private void AddAmmoSequence(object owner, string memberName, string label, HashSet<string> seen, int maxItems)
	{
		object obj = ReadMember(owner, memberName);
		if (!(obj is IEnumerable enumerable) || obj is string)
		{
			return;
		}
		int num = 0;
		try
		{
			foreach (object item in enumerable)
			{
				if (num < maxItems)
				{
					AddAmmoObjectGraph(item, label + "[" + num + "]", seen);
					num++;
					continue;
				}
				break;
			}
		}
		catch
		{
		}
	}

	private void AddAmmoObjectGraph(object value, string label, HashSet<string> seen)
	{
		if (value == null)
		{
			return;
		}
		AddNumericAmmoRoutes(value, label, seen);
		object obj = ReadMember(value, "gameObject");
		if (obj == null && value.GetType().Name.IndexOf("GameObject", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			obj = value;
		}
		if (obj == null)
		{
			return;
		}
		try
		{
			MethodInfo methodInfo = obj.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault(delegate(MethodInfo m)
			{
				if (!string.Equals(m.Name, "GetComponentsInChildren", StringComparison.Ordinal) || m.IsGenericMethodDefinition)
				{
					return false;
				}
				ParameterInfo[] parameters = m.GetParameters();
				return parameters.Length == 2 && parameters[0].ParameterType == typeof(Type) && parameters[1].ParameterType == typeof(bool);
			});
			if (methodInfo == null || !(methodInfo.Invoke(obj, new object[2]
			{
				typeof(MonoBehaviour),
				true
			}) is IEnumerable enumerable))
			{
				return;
			}
			int num = 0;
			foreach (object item in enumerable)
			{
				if (num++ < 48)
				{
					AddNumericAmmoRoutes(item, label + "." + item.GetType().Name, seen);
					continue;
				}
				break;
			}
		}
		catch
		{
		}
	}

	private void AddNumericAmmoRoutes(object target, string label, HashSet<string> seen)
	{
		if (target == null)
		{
			return;
		}
		Type type = target.GetType();
		try
		{
			PropertyInfo[] properties = type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (PropertyInfo propertyInfo in properties)
			{
				if (propertyInfo.CanRead && propertyInfo.CanWrite && propertyInfo.GetIndexParameters().Length == 0 && IsAmmoMemberName(propertyInfo.Name) && IsNumericType(propertyInfo.PropertyType))
				{
					AddAmmoRoute(target, propertyInfo.Name, label, seen);
				}
			}
			FieldInfo[] fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (FieldInfo fieldInfo in fields)
			{
				if (IsAmmoMemberName(fieldInfo.Name) && IsNumericType(fieldInfo.FieldType))
				{
					AddAmmoRoute(target, fieldInfo.Name, label, seen);
				}
			}
		}
		catch
		{
		}
	}

	private void AddAmmoRoute(object target, string memberName, string label, HashSet<string> seen)
	{
		string item = GetUnityInstanceId(target) + ":" + memberName.ToLowerInvariant();
		if (seen.Add(item))
		{
			double baseline = ToDouble(ReadMember(target, memberName), 0.0);
			_ammoRoutes.Add(new AmmoRoute(target, memberName, baseline));
			if (_loggedAmmoRoutes.Add(item))
			{
				MelonLogger.Msg("[SAM Mod Menu] Weapon ammo route: " + label + "." + memberName + " baseline=" + baseline.ToString("0.###"));
			}
		}
	}

	private static bool IsAmmoMemberName(string name)
	{
		string text = name.ToLowerInvariant();
		if (text.IndexOf("text", StringComparison.Ordinal) >= 0 || text.IndexOf("icon", StringComparison.Ordinal) >= 0 || text.IndexOf("time", StringComparison.Ordinal) >= 0 || text.IndexOf("delay", StringComparison.Ordinal) >= 0)
		{
			return false;
		}
		if (!(text == "ammo") && text.IndexOf("ammo", StringComparison.Ordinal) < 0 && !(text == "mag") && text.IndexOf("magazine", StringComparison.Ordinal) < 0 && text.IndexOf("bullet", StringComparison.Ordinal) < 0 && text.IndexOf("shell", StringComparison.Ordinal) < 0 && text.IndexOf("round", StringComparison.Ordinal) < 0 && text.IndexOf("clip", StringComparison.Ordinal) < 0 && text.IndexOf("chamber", StringComparison.Ordinal) < 0 && text.IndexOf("loaded", StringComparison.Ordinal) < 0 && text.IndexOf("fuel", StringComparison.Ordinal) < 0 && text.IndexOf("charge", StringComparison.Ordinal) < 0)
		{
			switch (text)
			{
			default:
				return text == "itemstorage2";
			case "storage":
			case "storage2":
			case "itemstorage":
				break;
			}
		}
		return true;
	}

	private void DiscoverStrongTypedAmmoComponents(HashSet<string> seen)
	{
		Transform val = FindPlayerTransform();
		if (val == null)
		{
			return;
		}
		int instanceID = ((Object)val).GetInstanceID();
		int num = 0;
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		foreach (Assembly assembly in assemblies)
		{
			string text = string.Empty;
			try
			{
				text = assembly.GetName().Name ?? string.Empty;
			}
			catch
			{
			}
			if (text.IndexOf("Assembly-CSharp", StringComparison.OrdinalIgnoreCase) < 0)
			{
				continue;
			}
			Type[] types;
			try
			{
				types = assembly.GetTypes();
			}
			catch
			{
				continue;
			}
			for (int j = 0; j < types.Length; j++)
			{
				if (num >= 96)
				{
					break;
				}
				Type type = types[j];
				if (type == null || type.IsAbstract || !typeof(Object).IsAssignableFrom(type) || !LooksLikeWeaponRuntimeType(type))
				{
					continue;
				}
				num++;
				IEnumerable enumerable = FindObjectsOfRuntimeType(type);
				if (enumerable == null)
				{
					continue;
				}
				try
				{
					foreach (object item in enumerable)
					{
						if (item != null)
						{
							object target = ReadMember(item, "transform");
							object obj3 = ReadMember(target, "root");
							if (obj3 != null && GetUnityInstanceId(obj3) == instanceID)
							{
								AddLocalPlayerComponent(item);
								AddNumericAmmoRoutes(item, type.Name, seen);
								RestoreAmmoVisualArrays(item);
							}
						}
					}
				}
				catch
				{
				}
			}
		}
	}

	private static bool LooksLikeWeaponRuntimeType(Type type)
	{
		try
		{
			string text = (type.Name ?? string.Empty).ToLowerInvariant();
			if (text.IndexOf("weapon") >= 0 || text.IndexOf("gun") >= 0 || text.IndexOf("shotgun") >= 0 || text.IndexOf("revolver") >= 0 || text.IndexOf("pistol") >= 0 || text.IndexOf("smg") >= 0 || text.IndexOf("flame") >= 0)
			{
				return true;
			}
			MethodInfo[] methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			for (int i = 0; i < methods.Length; i++)
			{
				string name = methods[i].Name;
				if (string.Equals(name, "Shoot", StringComparison.OrdinalIgnoreCase) || string.Equals(name, "ShootGun", StringComparison.OrdinalIgnoreCase) || string.Equals(name, "ShootSMG", StringComparison.OrdinalIgnoreCase) || string.Equals(name, "ShootShotgun", StringComparison.OrdinalIgnoreCase) || string.Equals(name, "ShootFlamethrower", StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
			}
		}
		catch
		{
		}
		return false;
	}

	private void RestoreAmmoVisualArrays(object owner)
	{
		if (owner == null)
		{
			return;
		}
		Type type = owner.GetType();
		try
		{
			PropertyInfo[] properties = type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (PropertyInfo propertyInfo in properties)
			{
				if (propertyInfo.CanRead && propertyInfo.GetIndexParameters().Length == 0)
				{
					string text = propertyInfo.Name.ToLowerInvariant();
					if (text.IndexOf("bulleticon") >= 0 || text.IndexOf("ammoicon") >= 0 || text.IndexOf("shellicon") >= 0)
					{
						RestoreActiveSequence(propertyInfo.GetValue(owner, null));
					}
				}
			}
			FieldInfo[] fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (FieldInfo fieldInfo in fields)
			{
				string text2 = fieldInfo.Name.ToLowerInvariant();
				if (text2.IndexOf("bulleticon") >= 0 || text2.IndexOf("ammoicon") >= 0 || text2.IndexOf("shellicon") >= 0)
				{
					RestoreActiveSequence(fieldInfo.GetValue(owner));
				}
			}
		}
		catch
		{
		}
	}

	private static void RestoreActiveSequence(object sequence)
	{
		if (!(sequence is IEnumerable enumerable) || sequence is string)
		{
			return;
		}
		try
		{
			foreach (object item in enumerable)
			{
				if (item == null)
				{
					continue;
				}
				MethodInfo method = item.GetType().GetMethod("SetActive", BindingFlags.Instance | BindingFlags.Public, null, new Type[1] { typeof(bool) }, null);
				if (method != null)
				{
					method.Invoke(item, new object[1] { true });
					continue;
				}
				object obj = ReadMember(item, "gameObject");
				if (obj != null)
				{
					MethodInfo method2 = obj.GetType().GetMethod("SetActive", BindingFlags.Instance | BindingFlags.Public, null, new Type[1] { typeof(bool) }, null);
					if (method2 != null)
					{
						method2.Invoke(obj, new object[1] { true });
					}
				}
			}
		}
		catch
		{
		}
	}

	private static bool IsNumericType(Type type)
	{
		Type type2 = Nullable.GetUnderlyingType(type) ?? type;
		TypeCode typeCode = Type.GetTypeCode(type2);
		if (typeCode != TypeCode.Byte && typeCode != TypeCode.SByte && typeCode != TypeCode.Int16 && typeCode != TypeCode.UInt16 && typeCode != TypeCode.Int32 && typeCode != TypeCode.UInt32 && typeCode != TypeCode.Int64 && typeCode != TypeCode.UInt64 && typeCode != TypeCode.Single && typeCode != TypeCode.Double)
		{
			return typeCode == TypeCode.Decimal;
		}
		return true;
	}

	private static object ReadSequenceSlot(object owner, string memberName, int index)
	{
		if (owner == null || index < 0)
		{
			return null;
		}
		object obj = ReadMember(owner, memberName);
		if (obj == null)
		{
			return null;
		}
		try
		{
			if (obj is Array array)
			{
				return (index < array.Length) ? array.GetValue(index) : null;
			}
			PropertyInfo property = obj.GetType().GetProperty("Item", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			PropertyInfo propertyInfo = obj.GetType().GetProperty("Length") ?? obj.GetType().GetProperty("Count");
			int num = ((propertyInfo == null) ? (-1) : ToInt(propertyInfo.GetValue(obj, null), -1));
			if (property != null && property.CanRead && index < num)
			{
				return property.GetValue(obj, new object[1] { index });
			}
		}
		catch
		{
		}
		return null;
	}

	private void RaiseSequenceSlot(object owner, string memberName, int index, int minValue)
	{
		object obj = ReadMember(owner, memberName);
		if (obj == null)
		{
			return;
		}
		try
		{
			if (obj is Array array)
			{
				if (index < array.Length)
				{
					object value = array.GetValue(index);
					if (ToDouble(value, 0.0) < (double)minValue)
					{
						array.SetValue(ConvertForType(minValue, array.GetType().GetElementType()), index);
					}
				}
				return;
			}
			Type type = obj.GetType();
			PropertyInfo propertyInfo = type.GetProperty("Length") ?? type.GetProperty("Count");
			int num = ((propertyInfo == null) ? (-1) : ToInt(propertyInfo.GetValue(obj, null), -1));
			if (index < 0 || index >= num)
			{
				return;
			}
			PropertyInfo property = type.GetProperty("Item", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (!(property == null) && property.CanRead && property.CanWrite)
			{
				object value2 = property.GetValue(obj, new object[1] { index });
				if (ToDouble(value2, 0.0) < (double)minValue)
				{
					property.SetValue(obj, ConvertForType(minValue, property.PropertyType), new object[1] { index });
				}
			}
		}
		catch
		{
		}
	}

	private void ApplyGodMode()
	{
		object target = _localPlayerManager ?? _localInventory;
		double num = ToDouble(ReadMember(target, "maxHealth"), 100.0);
		if (num < 1.0)
		{
			num = 100.0;
		}
		bool flag = ApplyHealthValue(target, num);
		SetMember(target, "inTakeDamageCooldown", true);
		SetMember(target, "damaged", false);
		for (int i = 0; i < _localPlayerComponents.Count; i++)
		{
			flag |= ApplyHealthValue(_localPlayerComponents[i], num);
		}
		if (!_godHealApplied)
		{
			_godHealApplied = true;
			TryInvokeZeroArg(target, "RecoverDamage");
			TryInvokeZeroArg(target, "SetHealthUI");
			if (flag || _runtimePatchesInstalled)
			{
				MelonLogger.Msg("[SAM Mod Menu] God Mode route: PlayerManager health + TakeDamage blocking.");
			}
		}
		if (!_godRouteLogged)
		{
			_godRouteLogged = true;
			MelonLogger.Msg("[SAM Mod Menu] God Mode max health: " + num.ToString("0.##") + ".");
		}
	}

	private static bool ApplyHealthValue(object target, double fallbackMax)
	{
		if (target == null)
		{
			return false;
		}
		double num = ToDouble(ReadMember(target, "maxHealth"), fallbackMax);
		if (num < 1.0)
		{
			num = fallbackMax;
		}
		bool flag = SetMember(target, "health", num);
		flag |= SetMember(target, "_health", num);
		return flag | SetMember(target, "xHealth", num);
	}

	private void ApplyInfiniteMoney()
	{
		if (!_moneyNetworkApplied)
		{
			double num = ToDouble(ReadMember(_localInventory, "money"), 0.0);
			double num2 = Math.Max(0.0, 999999.0 - num);
			bool flag = num2 > 0.5 && TryInvokeNumericArg(_localInventory, "ChangeMoney", num2);
			if (!flag && num2 > 0.5)
			{
				flag = TryInvokeNumericArg(_localInventory, "Rpc_CMD_ChangeMoney", num2);
			}
			if (!flag && num2 > 0.5)
			{
				for (int i = 0; i < _localPlayerComponents.Count; i++)
				{
					if (flag)
					{
						break;
					}
					flag = TryInvokeNumericArg(_localPlayerComponents[i], "ChangeMoney", num2) || TryInvokeNumericArg(_localPlayerComponents[i], "Rpc_CMD_ChangeMoney", num2);
				}
			}
			_moneyNetworkApplied = true;
			if (flag)
			{
				MelonLogger.Msg("[SAM Mod Menu] Shop Money route: InventoryManager.ChangeMoney(delta) + live field enforcement.");
			}
		}
		bool flag2 = SetMember(_localInventory, "money", 999999f);
		bool flag3 = _localPlayerManager != null && SetMember(_localPlayerManager, "money", 999999f);
		bool flag4 = SetSaveManagerMoney(999999f);
		bool flag5 = false;
		string[] array = new string[5] { "money", "currentMoney", "shopMoney", "cash", "balance" };
		for (int j = 0; j < _localPlayerComponents.Count; j++)
		{
			object obj = _localPlayerComponents[j];
			if (obj == null)
			{
				continue;
			}
			string name = obj.GetType().Name;
			if (name.IndexOf("Inventory", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Player", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Money", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Store", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Shop", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				for (int k = 0; k < array.Length; k++)
				{
					flag5 |= SetMember(obj, array[k], 999999f);
				}
			}
		}
		if (!_moneyRouteLogged && (flag2 || flag3 || flag4 || flag5))
		{
			_moneyRouteLogged = true;
			MelonLogger.Msg("[SAM Mod Menu] Shop Money live value: 999999.");
		}
		else if (!_moneyDiagnosticLogged && !flag2 && !flag3 && !flag4 && !flag5)
		{
			_moneyDiagnosticLogged = true;
			MelonLogger.Warning("[SAM Mod Menu] Shop Money route was not found. Send Latest.log.");
			LogFeatureMemberCandidates("money");
		}
	}

	private bool SetSaveManagerMoney(float amount)
	{
		Type type = _saveManagerType;
		if (type == null)
		{
			type = (_saveManagerType = FindLoadedType("SaveManager"));
		}
		if (type == null)
		{
			return false;
		}
		bool flag = SetStaticMember(type, "money", amount);
		string[] array = new string[4] { "Instance", "instance", "_instance", "s_instance" };
		for (int i = 0; i < array.Length; i++)
		{
			object obj = ReadStaticMember(type, array[i]);
			if (obj == null && string.Equals(array[i], "Instance", StringComparison.OrdinalIgnoreCase))
			{
				obj = TryInvokeStaticZeroArg(type, "get_Instance");
			}
			if (obj != null)
			{
				flag |= SetMember(obj, "money", amount);
				flag |= TryInvokeNumericArg(obj, "set_money", amount);
			}
		}
		if (Time.unscaledTime >= _nextSaveMoneyApply && typeof(Object).IsAssignableFrom(type))
		{
			_nextSaveMoneyApply = Time.unscaledTime + 1f;
			IEnumerable enumerable = FindObjectsOfRuntimeType(type);
			if (enumerable != null)
			{
				try
				{
					foreach (object item in enumerable)
					{
						flag |= SetMember(item, "money", amount);
					}
				}
				catch
				{
				}
			}
		}
		return flag;
	}

	private void ApplySpeedMultiplier()
	{
		string[] candidateNames = new string[12]
		{
			"speedMultiplier", "MovementSpeed", "movementSpeed", "moveMultiplier", "m_MoveSpeedMultiplier", "Speed", "moveSpeed", "curSpeed", "normalSpeed", "runSpeed",
			"walkSpeed", "sprintSpeed"
		};
		ApplyFeatureMultiplier(ref _speedRouteTarget, ref _speedRouteName, _speedMultiplier, "speed", candidateNames, ref _speedRouteLogged, "Speed");
	}

	private void ApplyJumpMultiplier()
	{
		string[] candidateNames = new string[10] { "m_JumpPower", "JumpPower", "jumpPower", "jumpForce", "JumpForce", "jumpHeight", "JumpHeight", "ToJumpImpulse", "ImpulseBeforeJump", "upSpeed" };
		ApplyFeatureMultiplier(ref _jumpRouteTarget, ref _jumpRouteName, _jumpMultiplier, "jump", candidateNames, ref _jumpRouteLogged, "Jump");
	}

	private void ApplyFeatureMultiplier(ref object routeTarget, ref string routeName, float multiplier, string bucket, string[] candidateNames, ref bool routeLogged, string displayName)
	{
		if (routeTarget != null && !string.IsNullOrEmpty(routeName))
		{
			if (ApplyMovementMultiplier(routeTarget, routeName, multiplier, bucket))
			{
				return;
			}
			routeTarget = null;
			routeName = null;
		}
		if (_localPlayerComponents.Count == 0)
		{
			CacheLocalPlayerComponents();
		}
		List<object> list = new List<object>();
		if (_localInventory != null)
		{
			list.Add(_localInventory);
		}
		if (_localPlayerManager != null && !list.Contains(_localPlayerManager))
		{
			list.Add(_localPlayerManager);
		}
		for (int i = 0; i < _localPlayerComponents.Count; i++)
		{
			if (!list.Contains(_localPlayerComponents[i]))
			{
				list.Add(_localPlayerComponents[i]);
			}
		}
		for (int j = 0; j < list.Count; j++)
		{
			object obj = list[j];
			if (obj == null)
			{
				continue;
			}
			foreach (string text in candidateNames)
			{
				if (IsNumeric(ReadMember(obj, text)) && ApplyMovementMultiplier(obj, text, multiplier, bucket))
				{
					routeTarget = obj;
					routeName = text;
					if (!routeLogged)
					{
						routeLogged = true;
						string fullName = obj.GetType().FullName;
						MelonLogger.Msg("[SAM Mod Menu] " + displayName + " route: " + fullName + "." + text + ".");
					}
					return;
				}
			}
		}
		if (!routeLogged)
		{
			routeLogged = true;
			MelonLogger.Warning("[SAM Mod Menu] " + displayName + " route was not found on the local player. Send Latest.log.");
			LogFeatureMemberCandidates(displayName.ToLowerInvariant());
		}
	}

	private void LogFeatureMemberCandidates(string keyword)
	{
		List<string> list = new List<string>();
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		for (int i = 0; i < _localPlayerComponents.Count; i++)
		{
			object obj = _localPlayerComponents[i];
			if (obj == null)
			{
				continue;
			}
			Type type = obj.GetType();
			try
			{
				PropertyInfo[] properties = type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				foreach (PropertyInfo propertyInfo in properties)
				{
					if (propertyInfo.Name.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
					{
						string item = type.FullName + "." + propertyInfo.Name + ":" + propertyInfo.PropertyType.Name;
						if (hashSet.Add(item))
						{
							list.Add(item);
						}
					}
				}
				FieldInfo[] fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				foreach (FieldInfo fieldInfo in fields)
				{
					if (fieldInfo.Name.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
					{
						string item2 = type.FullName + "." + fieldInfo.Name + ":" + fieldInfo.FieldType.Name;
						if (hashSet.Add(item2))
						{
							list.Add(item2);
						}
					}
				}
			}
			catch
			{
			}
		}
		string text = ((list.Count == 0) ? "none" : string.Join(", ", list.Take(60).ToArray()));
		MelonLogger.Msg("[SAM Mod Menu] " + keyword.ToUpperInvariant() + " member candidates: " + text);
	}

	private bool ApplyMovementMultiplier(object target, string memberName, float multiplier, string bucket)
	{
		object value = ReadMember(target, memberName);
		if (!IsNumeric(value))
		{
			return false;
		}
		string key = bucket + ":" + GetUnityInstanceId(target) + ":" + memberName.ToLowerInvariant();
		double num = Convert.ToDouble(value);
		if (!_originalValues.ContainsKey(key))
		{
			double value2 = num;
			if (Math.Abs(value2) < 0.0001 && memberName.IndexOf("multiplier", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				value2 = 1.0;
			}
			_originalValues[key] = value2;
		}
		double num2 = _originalValues[key];
		return SetMember(target, memberName, num2 * (double)multiplier);
	}

	private void ReapplyMovementMultipliers()
	{
		_movementSampleReady = false;
	}

	private void RestoreMovementValues()
	{
		RestoreMovementValue(_speedRouteTarget, _speedRouteName, "speed");
		RestoreMovementValue(_jumpRouteTarget, _jumpRouteName, "jump");
		_movementSampleReady = false;
	}

	private void RestoreMovementValue(object target, string memberName, string bucket)
	{
		if (target != null && !string.IsNullOrEmpty(memberName))
		{
			string key = bucket + ":" + GetUnityInstanceId(target) + ":" + memberName.ToLowerInvariant();
			if (_originalValues.TryGetValue(key, out var value))
			{
				SetMember(target, memberName, value);
			}
		}
	}

	private void ResetPlayerFeatureRoutes()
	{
		_speedRouteTarget = null;
		_speedRouteName = null;
		_jumpRouteTarget = null;
		_jumpRouteName = null;
		_speedRouteLogged = false;
		_jumpRouteLogged = false;
		_localPlayerComponents.Clear();
		_localComponentsLogged = false;
		_ammoRoutes.Clear();
		_loggedAmmoRoutes.Clear();
		_lastAmmoHoldingIndex = int.MinValue;
		_nextAmmoDiscoveryTime = 0f;
		_movementSampleReady = false;
		_ammoRouteWarningLogged = false;
		ClearAmmoShotSnapshot();
		_ammoSnapshotCapturedLogged = false;
		_ammoSnapshotRestoreLogged.Clear();
		_ammoSnapshotMemberLogged.Clear();
		_godHealApplied = false;
		_godRouteLogged = false;
		_moneyNetworkApplied = false;
		_moneyRouteLogged = false;
		_moneyDiagnosticLogged = false;
		_nextSaveMoneyApply = 0f;
	}

	private void OnNoclipChanged(bool enabled)
	{
		SetupNoclip(enabled);
	}

	private void OnGodModeChanged(bool enabled)
	{
		if (enabled)
		{
			_godHealApplied = false;
			TryInstallRuntimePatches();
		}
		else if (_localInventory != null)
		{
			SetMember(_localInventory, "godMode", false);
			SetMember(_localInventory, "godModeOn", false);
			SetMember(_localInventory, "godModeOff", true);
			if (_localPlayerManager != null)
			{
				SetMember(_localPlayerManager, "godMode", false);
				SetMember(_localPlayerManager, "godModeOn", false);
				SetMember(_localPlayerManager, "godModeOff", true);
			}
			object target = _localPlayerManager ?? _localInventory;
			SetMember(target, "inTakeDamageCooldown", false);
			TryInvokeZeroArg(target, "FinishTakeDamageCooldown");
			_godHealApplied = false;
		}
	}

	private void OnInfiniteMoneyChanged(bool enabled)
	{
		_moneyNetworkApplied = false;
		_moneyRouteLogged = false;
		_moneyDiagnosticLogged = false;
		_nextSaveMoneyApply = 0f;
	}

	private void OnInfiniteAmmoChanged(bool enabled)
	{
		_ammoRoutes.Clear();
		_lastAmmoHoldingIndex = int.MinValue;
		_nextAmmoDiscoveryTime = 0f;
		_movementSampleReady = false;
		_ammoRouteWarningLogged = false;
		_ammoStorageLockLogged.Clear();
		ClearAmmoShotSnapshot();
		_ammoSnapshotCapturedLogged = false;
		_ammoSnapshotRestoreLogged.Clear();
		_ammoSnapshotMemberLogged.Clear();
		ResetExactAmmoState();
		_exactAmmoRestoreLogged.Clear();
		if (enabled)
		{
			TryInstallRuntimePatches();
		}
	}

	private void OnInfiniteClipChanged(bool enabled)
	{
		_infiniteClipRestoreLogged.Clear();
	}

	private void TryInstallRuntimePatches()
	{
		if (_runtimePatchesInstalled || _runtimePatchesAttempted)
		{
			return;
		}
		Type type = FindLoadedType("HarmonyLib.Harmony");
		Type harmonyMethodType = FindLoadedType("HarmonyLib.HarmonyMethod");
		Type type2 = FindLoadedType("InventoryManager");
		Type type3 = FindLoadedType("PlayerManager");
		if (type == null || harmonyMethodType == null || type2 == null)
		{
			return;
		}
		_runtimePatchesAttempted = true;
		try
		{
			object obj = Activator.CreateInstance(type, "chadi7bark.shiftatmidnight.modmenu.runtimefix026");
			MethodInfo methodInfo = type.GetMethods(BindingFlags.Instance | BindingFlags.Public).FirstOrDefault(delegate(MethodInfo m)
			{
				if (!string.Equals(m.Name, "Patch", StringComparison.Ordinal))
				{
					return false;
				}
				ParameterInfo[] parameters = m.GetParameters();
				return parameters.Length >= 2 && typeof(MethodBase).IsAssignableFrom(parameters[0].ParameterType) && parameters[1].ParameterType == harmonyMethodType;
			});
			if (methodInfo == null)
			{
				throw new MissingMethodException("Harmony.Patch was not found.");
			}
			MethodInfo method = typeof(ModMenu).GetMethod("GodModeDamagePrefix", BindingFlags.Static | BindingFlags.Public);
			MethodInfo method2 = typeof(ModMenu).GetMethod("InfiniteAmmoActionPrefix", BindingFlags.Static | BindingFlags.Public);
			MethodInfo method3 = typeof(ModMenu).GetMethod("InfiniteAmmoActionPostfix", BindingFlags.Static | BindingFlags.Public);
			object obj2 = Activator.CreateInstance(harmonyMethodType, method);
			object obj3 = Activator.CreateInstance(harmonyMethodType, method2);
			object obj4 = Activator.CreateInstance(harmonyMethodType, method3);
			MethodInfo method4 = typeof(ModMenu).GetMethod("InfiniteAmmoStoragePrefix", BindingFlags.Static | BindingFlags.Public);
			object obj5 = Activator.CreateInstance(harmonyMethodType, method4);
			_runtimeHarmony = obj;
			_runtimePatchMethod = methodInfo;
			_runtimeGodPrefix = obj2;
			_runtimeAmmoPrefix = obj3;
			_runtimeAmmoPostfix = obj4;
			_runtimeStoragePrefix = obj5;
			string[] methodNames = new string[5] { "TakeDamage", "Rpc_TakeDamage", "Rpc_CMD_TakeDamage", "TookDamage", "DealStunDamage" };
			string[] methodNames2 = new string[0];
			int num = PatchNamedMethods(obj, methodInfo, obj2, type2, methodNames);
			int num2 = PatchNamedMethods(obj, methodInfo, obj3, obj4, type2, methodNames2);
			_runtimePatchedTypes.Add(type2.AssemblyQualifiedName ?? type2.FullName);
			if (type3 != null && type3 != type2)
			{
				num += PatchNamedMethods(obj, methodInfo, obj2, type3, methodNames);
				num2 += PatchNamedMethods(obj, methodInfo, obj3, obj4, type3, methodNames2);
				_runtimePatchedTypes.Add(type3.AssemblyQualifiedName ?? type3.FullName);
			}
			int num3 = (_realAmmoStoragePatchCount = PatchAllExactThreeIntMethodsNamed(obj, methodInfo, obj5, "ChangePlayerItemStorage"));
			_runtimePatchesInstalled = num > 0 || num2 > 0 || num3 > 0;
			MelonLogger.Msg("[SAM Mod Menu] Runtime patches: damage=" + num + ", ammo-reload=" + num2 + ", storage-observer=" + num3 + ".");
			if (num3 == 0)
			{
				MelonLogger.Warning("[SAM Mod Menu] REAL ammo storage hook was not found at startup. It will retry after the local player resolves.");
			}
		}
		catch (Exception ex)
		{
			_runtimePatchesInstalled = false;
			MelonLogger.Warning("[SAM Mod Menu] Runtime patch setup failed; field-enforcement fallbacks remain active: " + UnwrapException(ex).Message);
		}
	}

	private void PatchLocalPlayerComponentMethods()
	{
		if (_runtimeHarmony == null || _runtimePatchMethod == null || _runtimeGodPrefix == null || _runtimeAmmoPrefix == null || _runtimeAmmoPostfix == null)
		{
			return;
		}
		string[] methodNames = new string[5] { "TakeDamage", "Rpc_TakeDamage", "Rpc_CMD_TakeDamage", "TookDamage", "DealStunDamage" };
		string[] methodNames2 = new string[0];
		int num = 0;
		int num2 = 0;
		for (int i = 0; i < _localPlayerComponents.Count; i++)
		{
			object obj = _localPlayerComponents[i];
			if (obj != null)
			{
				Type type = obj.GetType();
				string item = type.AssemblyQualifiedName ?? type.FullName;
				if (_runtimePatchedTypes.Add(item))
				{
					num += PatchNamedMethods(_runtimeHarmony, _runtimePatchMethod, _runtimeGodPrefix, type, methodNames);
					num2 += PatchNamedMethods(_runtimeHarmony, _runtimePatchMethod, _runtimeAmmoPrefix, _runtimeAmmoPostfix, type, methodNames2);
				}
			}
		}
		if (num > 0 || num2 > 0)
		{
			MelonLogger.Msg("[SAM Mod Menu] Local component patches added: damage=" + num + ", ammo-reload=" + num2 + ".");
		}
	}

	private void TryInstallRealAmmoStoragePatch()
	{
		if (_realAmmoStoragePatchCount <= 0 && _runtimeHarmony != null && !(_runtimePatchMethod == null) && _runtimeStoragePrefix != null)
		{
			int num = PatchAllExactThreeIntMethodsNamed(_runtimeHarmony, _runtimePatchMethod, _runtimeStoragePrefix, "ChangePlayerItemStorage");
			if (num > 0)
			{
				_realAmmoStoragePatchCount += num;
				MelonLogger.Msg("[SAM Mod Menu] REAL ammo storage retry succeeded. Hooks=" + _realAmmoStoragePatchCount + ".");
			}
			else if (!_realAmmoStorageSearchLogged)
			{
				_realAmmoStorageSearchLogged = true;
				MelonLogger.Warning("[SAM Mod Menu] REAL ammo storage method still not found after player resolve. Send Latest.log if ammo decreases.");
			}
		}
	}

	private static int PatchAllExactThreeIntMethodsNamed(object harmony, MethodInfo patchMethod, object prefix, string methodName)
	{
		int num = 0;
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		IEnumerable<Assembly> enumerable = assemblies.OrderByDescending((Assembly a) => string.Equals(a.GetName().Name, "Assembly-CSharp", StringComparison.OrdinalIgnoreCase));
		foreach (Assembly item2 in enumerable)
		{
			string text = string.Empty;
			try
			{
				text = item2.GetName().Name ?? string.Empty;
			}
			catch
			{
			}
			if (!string.Equals(text, "Assembly-CSharp", StringComparison.OrdinalIgnoreCase) && text.IndexOf("Assembly-CSharp", StringComparison.OrdinalIgnoreCase) < 0)
			{
				continue;
			}
			Type[] loadableTypes = GetLoadableTypes(item2);
			foreach (Type type in loadableTypes)
			{
				if (type == null)
				{
					continue;
				}
				MethodInfo[] methods;
				try
				{
					methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				}
				catch
				{
					continue;
				}
				foreach (MethodInfo methodInfo in methods)
				{
					if (!string.Equals(methodInfo.Name, methodName, StringComparison.Ordinal) || methodInfo.IsStatic || methodInfo.IsAbstract || methodInfo.ContainsGenericParameters)
					{
						continue;
					}
					ParameterInfo[] parameters = methodInfo.GetParameters();
					if (parameters.Length != 3 || parameters[0].ParameterType != typeof(int) || parameters[1].ParameterType != typeof(int) || parameters[2].ParameterType != typeof(int))
					{
						continue;
					}
					string item = (type.AssemblyQualifiedName ?? type.FullName ?? type.Name) + "::" + methodInfo.ToString();
					if (hashSet.Add(item))
					{
						try
						{
							ParameterInfo[] parameters2 = patchMethod.GetParameters();
							object[] array = new object[parameters2.Length];
							array[0] = methodInfo;
							array[1] = prefix;
							patchMethod.Invoke(harmony, array);
							num++;
							MelonLogger.Msg("[SAM Mod Menu] REAL ammo storage hook attached: " + (type.FullName ?? type.Name) + "." + methodInfo.Name + "(int,int,int)");
						}
						catch (Exception ex)
						{
							MelonLogger.Warning("[SAM Mod Menu] REAL ammo storage hook skipped: " + (type.FullName ?? type.Name) + "." + methodInfo.Name + " - " + UnwrapException(ex).Message);
						}
					}
				}
			}
		}
		return num;
	}

	private static Type[] GetLoadableTypes(Assembly asm)
	{
		if (asm == null)
		{
			return new Type[0];
		}
		try
		{
			return asm.GetTypes();
		}
		catch (ReflectionTypeLoadException ex)
		{
			return (ex.Types == null) ? new Type[0] : ex.Types.Where((Type t) => t != null).ToArray();
		}
		catch
		{
			return new Type[0];
		}
	}

	private static int PatchExactThreeIntMethod(object harmony, MethodInfo patchMethod, object prefix, Type targetType, string methodName)
	{
		try
		{
			MethodInfo methodInfo = targetType.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault(delegate(MethodInfo m)
			{
				if (!string.Equals(m.Name, methodName, StringComparison.Ordinal) || m.IsStatic || m.IsAbstract || m.ContainsGenericParameters)
				{
					return false;
				}
				ParameterInfo[] parameters2 = m.GetParameters();
				return parameters2.Length == 3 && parameters2[0].ParameterType == typeof(int) && parameters2[1].ParameterType == typeof(int) && parameters2[2].ParameterType == typeof(int);
			});
			if (methodInfo == null)
			{
				return 0;
			}
			ParameterInfo[] parameters = patchMethod.GetParameters();
			object[] array = new object[parameters.Length];
			array[0] = methodInfo;
			array[1] = prefix;
			patchMethod.Invoke(harmony, array);
			return 1;
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[SAM Mod Menu] Real ammo storage patch skipped: " + targetType.Name + "." + methodName + " - " + UnwrapException(ex).Message);
			return 0;
		}
	}

	private static int PatchNamedMethods(object harmony, MethodInfo patchMethod, object prefix, Type targetType, string[] methodNames)
	{
		return PatchNamedMethods(harmony, patchMethod, prefix, null, targetType, methodNames);
	}

	private static int PatchNamedMethods(object harmony, MethodInfo patchMethod, object prefix, object postfix, Type targetType, string[] methodNames)
	{
		int num = 0;
		MethodInfo[] methods;
		try
		{
			methods = targetType.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		}
		catch
		{
			return 0;
		}
		foreach (MethodInfo original in methods)
		{
			if (original.IsStatic || original.IsAbstract || original.ContainsGenericParameters || !methodNames.Any((string name) => string.Equals(name, original.Name, StringComparison.OrdinalIgnoreCase)))
			{
				continue;
			}
			try
			{
				ParameterInfo[] parameters = patchMethod.GetParameters();
				object[] array = new object[parameters.Length];
				array[0] = original;
				array[1] = prefix;
				if (array.Length > 2)
				{
					array[2] = postfix;
				}
				patchMethod.Invoke(harmony, array);
				num++;
			}
			catch (Exception ex)
			{
				MelonLogger.Warning("[SAM Mod Menu] Patch skipped: " + targetType.Name + "." + original.Name + " - " + UnwrapException(ex).Message);
			}
		}
		return num;
	}

	public static bool GodModeDamagePrefix(object __instance)
	{
		ModMenu instance = Instance;
		if (instance == null || !instance._godMode)
		{
			return true;
		}
		return !instance.IsLocalPlayerRuntimeObject(__instance);
	}

	public static void InfiniteAmmoActionPrefix(object __instance)
	{
	}

	public static void InfiniteAmmoActionPostfix(object __instance)
	{
	}

	public static void InfiniteAmmoStoragePrefix(object __instance, int __0, ref int __1, ref int __2)
	{
		ModMenu instance = Instance;
		if (instance != null && instance._infiniteAmmo && instance._localInventory != null)
		{
			instance.LockWeaponStorageArgs(__0, ref __1, ref __2);
		}
	}

	private bool IsLocalPlayerRuntimeObject(object candidate)
	{
		if (candidate == null)
		{
			return false;
		}
		if (object.ReferenceEquals(candidate, _localInventory) || object.ReferenceEquals(candidate, _localPlayerManager))
		{
			return true;
		}
		int unityInstanceId = GetUnityInstanceId(candidate);
		if ((_localInventory != null && unityInstanceId == GetUnityInstanceId(_localInventory)) || (_localPlayerManager != null && unityInstanceId == GetUnityInstanceId(_localPlayerManager)))
		{
			return true;
		}
		if (HasInputAuthority(candidate))
		{
			return true;
		}
		try
		{
			object target = ReadMember(candidate, "transform");
			object obj = ReadMember(target, "root");
			Transform val = FindPlayerTransform();
			return obj != null && val != null && GetUnityInstanceId(obj) == ((Object)val).GetInstanceID();
		}
		catch
		{
		}
		return false;
	}

	private static Exception UnwrapException(Exception ex)
	{
		Exception ex2 = ex;
		while (ex2 is TargetInvocationException && ex2.InnerException != null)
		{
			ex2 = ex2.InnerException;
		}
		return ex2;
	}

	private void RunMovementDeltaBoost()
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0117: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		Transform val = FindPlayerTransform();
		if (val == null)
		{
			_movementSampleReady = false;
			return;
		}
		Vector3 position = val.position;
		if (!_movementSampleReady)
		{
			_lastMovementSamplePosition = position;
			_movementSampleReady = true;
			return;
		}
		Vector3 val2 = position - _lastMovementSamplePosition;
		_lastMovementSamplePosition = position;
		if (Math.Abs(val2.x) > 2f || Math.Abs(val2.y) > 2f || Math.Abs(val2.z) > 2f)
		{
			return;
		}
		Vector3 zero = Vector3.zero;
		if (_speedMultiplier > 1.001f)
		{
			zero.x = val2.x * (_speedMultiplier - 1f);
			zero.z = val2.z * (_speedMultiplier - 1f);
		}
		if (_jumpMultiplier > 1.001f && val2.y > 0.0005f)
		{
			zero.y = val2.y * (_jumpMultiplier - 1f);
		}
		if (!(((Vector3)(ref zero)).sqrMagnitude < 1E-07f))
		{
			if (!TryMoveCharacterController(zero))
			{
				val.position += zero;
			}
			_lastMovementSamplePosition = val.position;
		}
	}

	private bool TryMoveCharacterController(Vector3 motion)
	{
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			Transform val = FindPlayerTransform();
			if (val == null)
			{
				return false;
			}
			if (_characterController == null)
			{
				_characterController = ((Component)val).GetComponentInChildren<CharacterController>(true);
				if (_characterController == null)
				{
					_characterController = ((Component)val).GetComponentInParent<CharacterController>();
				}
				_characterControllerMoveMethod = null;
			}
			if (_characterController == null || !((Collider)_characterController).enabled)
			{
				return false;
			}
			if (_characterControllerMoveMethod == null)
			{
				_characterControllerMoveMethod = ((object)_characterController).GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault(delegate(MethodInfo m)
				{
					if (!string.Equals(m.Name, "Move", StringComparison.Ordinal))
					{
						return false;
					}
					ParameterInfo[] parameters = m.GetParameters();
					return parameters.Length == 1 && parameters[0].ParameterType == typeof(Vector3);
				});
			}
			if (_characterControllerMoveMethod == null)
			{
				return false;
			}
			_characterControllerMoveMethod.Invoke(_characterController, new object[1] { motion });
			return true;
		}
		catch
		{
			return false;
		}
	}

	private void SetupNoclip(bool enabled)
	{
		try
		{
			if (enabled)
			{
				Transform val = (_noclipTransform = FindPlayerTransform());
				if (val != null)
				{
					_characterController = ((Component)val).GetComponentInChildren<CharacterController>(true);
					if (_characterController == null)
					{
						_characterController = ((Component)val).GetComponentInParent<CharacterController>();
					}
					if (_characterController != null)
					{
						_characterControllerWasEnabled = ((Collider)_characterController).enabled;
						((Collider)_characterController).enabled = false;
					}
				}
			}
			else
			{
				if (_characterController != null)
				{
					((Collider)_characterController).enabled = _characterControllerWasEnabled;
				}
				_characterController = null;
				_noclipTransform = null;
			}
		}
		catch
		{
		}
	}

	private Transform FindPlayerTransform()
	{
		try
		{
			object localPlayerManager = _localPlayerManager;
			MonoBehaviour val = (MonoBehaviour)((localPlayerManager is MonoBehaviour) ? localPlayerManager : null);
			if (val != null)
			{
				return ((Component)val).transform.root;
			}
			object localInventory = _localInventory;
			MonoBehaviour val2 = (MonoBehaviour)((localInventory is MonoBehaviour) ? localInventory : null);
			if (val2 != null)
			{
				return ((Component)val2).transform.root;
			}
		}
		catch
		{
		}
		return null;
	}

	private void RunNoclipMovement()
	{
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		if (_noclipTransform == null)
		{
			SetupNoclip(enabled: true);
		}
		if (_noclipTransform != null)
		{
			Camera main = Camera.main;
			Transform val = ((main != null) ? ((Component)main).transform : _noclipTransform);
			Vector3 val2 = Vector3.zero;
			if (Input.GetKey((KeyCode)119))
			{
				val2 += val.forward;
			}
			if (Input.GetKey((KeyCode)115))
			{
				val2 -= val.forward;
			}
			if (Input.GetKey((KeyCode)100))
			{
				val2 += val.right;
			}
			if (Input.GetKey((KeyCode)97))
			{
				val2 -= val.right;
			}
			if (Input.GetKey((KeyCode)32))
			{
				val2 += Vector3.up;
			}
			if (Input.GetKey((KeyCode)306) || Input.GetKey((KeyCode)305))
			{
				val2 -= Vector3.up;
			}
			if (((Vector3)(ref val2)).sqrMagnitude > 1f)
			{
				((Vector3)(ref val2)).Normalize();
			}
			float num = ((Input.GetKey((KeyCode)304) || Input.GetKey((KeyCode)303)) ? 2.5f : 1f);
			Transform noclipTransform = _noclipTransform;
			noclipTransform.position += val2 * (_noclipSpeed * num * Time.unscaledDeltaTime);
		}
	}

	private void LoadBackends()
	{
		AddBackend("doppel", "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DQAuABMAQwQuACMAuwQuABsAsgQhBCMBBQJABCMBBQInAT4BZwGnAcMB6gE5AloCagJ1AqQCxgLnAgMDEgMpAzwDQgN0A8AD3APqA+8D/gMXBCwEPgRyAZUBDwIcAlQDBIAAAAAAAAAAAAAAAAAAAAAAjQYAAAAAAAAAAAAAAAAAAAAAWwAAAAAABAAAAAAAAAAAAAAAAQBwAAAAAAAEAAAAAAAAAAAAAAABAI4AAAAAAAMAAgAAAAA8TW9kdWxlPgBEb3BwZWxnYW5nZXJEZXRlY3Rvci5kbGwARGV0ZWN0b3JNb2QAU2hpZnRBdE1pZG5pZ2h0RG9wcGVsZ2FuZ2VyRGV0ZWN0b3IASGl0SW5mbwBNZWxvbkxvYWRlcgBNZWxvbk1vZABtc2NvcmxpYgBTeXN0ZW0AT2JqZWN0AFByZWZpeABTeXN0ZW0uQ29yZQBTeXN0ZW0uQ29sbGVjdGlvbnMuR2VuZXJpYwBIYXNoU2V0YDEAX2RvcHBlbFByZWZhYk5hbWVzAFR5cGUAX3Jlc291cmNlc1R5cGUAX25wY1R5cGUAX3N0b3JlQnJvd3NlQmVoYXZpb3VyVHlwZQBfY2FtZXJhVHlwZQBfcmF5VHlwZQBfcGh5c2ljc1R5cGUAX3JheWNhc3RIaXRUeXBlAF9xdWVyeVRyaWdnZXJJbnRlcmFjdGlvblR5cGUAX2d1aVR5cGUAX2d1aVN0eWxlVHlwZQBfcmVjdFR5cGUAX2NvbG9yVHlwZQBfc2NyZWVuVHlwZQBfdGV4dEFuY2hvclR5cGUAX2ZvbnRTdHlsZVR5cGUAU3lzdGVtLlJlZmxlY3Rpb24ATWV0aG9kSW5mbwBfcmF5Y2FzdE1ldGhvZABfcmF5Y2FzdEFsbE1ldGhvZABfZ3VpTGFiZWxNZXRob2QAX3F1ZXJ5VHJpZ2dlcklnbm9yZQBfcXVlcnlUcmlnZ2VyQ29sbGlkZQBfd2FybmluZ1N0eWxlAF9zaGFkb3dTdHlsZQBfcmVzb2x2ZWQAX2NhdGFsb2dBdHRlbXB0ZWQAX2NhdGFsb2dSZWFkeQBfd2FzRGV0ZWN0aW5nAERhdGVUaW1lAF9uZXh0UmVzb2x2ZUF0dGVtcHQAX25leHRDYXRhbG9nQXR0ZW1wdABfbmV4dERldGVjdGlvblRpY2sAX3dhcm5pbmdVbnRpbABPbkluaXRpYWxpemVNZWxvbgBPblVwZGF0ZQBPbkdVSQBSZXNvbHZlUnVudGltZQBCdWlsZERvcHBlbENhdGFsb2cASXNMb29raW5nQXREb3BwZWxnYW5nZXIAVHJ5U2luZ2xlUmF5Y2FzdABUcnlWZWhpY2xlT2NjdXBhbnRSYXljYXN0AExvb2tzTGlrZVZlaGljbGVIaWVyYXJjaHkAQ29udGFpbnNWZWhpY2xlV29yZABJc0RvcHBlbEhpZXJhcmNoeQBHZXRDb21wb25lbnRCeVR5cGUARmluZFJheWNhc3RNZXRob2QARmluZFJheWNhc3RBbGxNZXRob2QAR2V0TWFpbkNhbWVyYQBDcmVhdGVSYXkAT2Zmc2V0VmVjdG9yAEVuc3VyZUd1aVN0eWxlcwBDcmVhdGVDb2xvcgBEcmF3TGFiZWwAQ3JlYXRlUmVjdABGaW5kT2JqZWN0c09mVHlwZUFsbABUb09iamVjdEFycmF5AE5vcm1hbGl6ZVByZWZhYk5hbWUAUmVhZE1lbWJlcgBTZXRNZW1iZXIAUmVhZEJvb2wAUmVhZFN0YXRpY0ludABTYWZlTmFtZQBGaW5kTG9hZGVkVHlwZQBTYWZlTWV0aG9kcwBFeGNlcHRpb24ARmxhdHRlbgAuY3RvcgBDb2xsaWRlcgBUcmFuc2Zvcm0ARGlzdGFuY2UASXNUcmlnZ2VyAHJheQBxdWVyeVRyaWdnZXJNb2RlAGhpdFRyYW5zZm9ybQBTeXN0ZW0uUnVudGltZS5JbnRlcm9wU2VydmljZXMAT3V0QXR0cmlidXRlAGNvbGxpZGVyAGRpc3RhbmNlAGZpcnN0Q29sbGlkZXIAZmlyc3RUcmFuc2Zvcm0AZmlyc3REaXN0YW5jZQB0cmFuc2Zvcm0AbmFtZQBnYW1lT2JqZWN0AHRhcmdldFR5cGUAb3JpZ2luAGRpcmVjdGlvbgBwb3NpdGlvbgBmb3J3YXJkAGFtb3VudAByAGcAYgBhAHgAeQB3aWR0aABoZWlnaHQAdGV4dABzdHlsZQB3AGgAbGltaXQAcmF3AHRhcmdldAB2YWx1ZQBmYWxsYmFjawB0eXBlAG9iagBmdWxsTmFtZQBleABNZWxvbkluZm9BdHRyaWJ1dGUAU3lzdGVtLlJ1bnRpbWUuQ29tcGlsZXJTZXJ2aWNlcwBDb21waWxhdGlvblJlbGF4YXRpb25zQXR0cmlidXRlAFJ1bnRpbWVDb21wYXRpYmlsaXR5QXR0cmlidXRlAERvcHBlbGdhbmdlckRldGVjdG9yAE1lbG9uTG9nZ2VyAE1zZwBnZXRfVXRjTm93AG9wX0xlc3NUaGFuAEFkZFNlY29uZHMAb3BfR3JlYXRlclRoYW5PckVxdWFsAEFkZE1pbGxpc2Vjb25kcwBvcF9HcmVhdGVyVGhhbgBvcF9FcXVhbGl0eQBFbnZpcm9ubWVudABnZXRfVGlja0NvdW50AE1hdGgAU2luAFJvdW5kAEludDMyAEVudW0AUGFyc2UAQWN0aXZhdG9yAENyZWF0ZUluc3RhbmNlAFN0cmluZwBDb25jYXQAV2FybmluZwBTdHJpbmdDb21wYXJlcgBnZXRfT3JkaW5hbElnbm9yZUNhc2UASUVxdWFsaXR5Q29tcGFyZXJgMQBJc051bGxPckVtcHR5AEFkZABnZXRfQ291bnQAQ2xlYXIARW51bWVyYXRvcgBHZXRFbnVtZXJhdG9yAGdldF9DdXJyZW50AE1vdmVOZXh0AElEaXNwb3NhYmxlAERpc3Bvc2UAU2luZ2xlAE1ldGhvZEJhc2UASW52b2tlAFN5c3RlbS5HbG9iYWxpemF0aW9uAEN1bHR1cmVJbmZvAGdldF9JbnZhcmlhbnRDdWx0dXJlAENvbnZlcnQASUZvcm1hdFByb3ZpZGVyAFRvQm9vbGVhbgBUb1NpbmdsZQA8VHJ5VmVoaWNsZU9jY3VwYW50UmF5Y2FzdD5iX18wAENvbXBhcmlzb25gMQBDUyQ8PjlfX0NhY2hlZEFub255bW91c01ldGhvZERlbGVnYXRlMQBDb21waWxlckdlbmVyYXRlZEF0dHJpYnV0ZQBDb21wYXJlVG8ATGlzdGAxAFNvcnQAZ2V0X0l0ZW0AVG9Mb3dlckludmFyaWFudABJbmRleE9mAG9wX0luZXF1YWxpdHkAQ29udGFpbnMAU3RyaW5nQ29tcGFyaXNvbgBHZXRUeXBlAE1lbWJlckluZm8AZ2V0X05hbWUARXF1YWxzAGdldF9Jc0dlbmVyaWNNZXRob2REZWZpbml0aW9uAFBhcmFtZXRlckluZm8AR2V0UGFyYW1ldGVycwBnZXRfUGFyYW1ldGVyVHlwZQBSdW50aW1lVHlwZUhhbmRsZQBHZXRUeXBlRnJvbUhhbmRsZQBNYWtlR2VuZXJpY01ldGhvZABnZXRfSXNTdGF0aWMAZ2V0X0lzQnlSZWYAR2V0RWxlbWVudFR5cGUAUHJvcGVydHlJbmZvAEJpbmRpbmdGbGFncwBHZXRQcm9wZXJ0eQBHZXRWYWx1ZQBDb25zdHJ1Y3RvckluZm8AR2V0Q29uc3RydWN0b3JzAEJvb2xlYW4AU3lzdGVtLkNvbGxlY3Rpb25zAElFbnVtZXJhYmxlAElFbnVtZXJhdG9yAFRvQXJyYXkAVG9JbnQzMgBFbXB0eQBUcmltAEVuZHNXaXRoAGdldF9MZW5ndGgAU3Vic3RyaW5nAGdldF9DYW5SZWFkAEdldEluZGV4UGFyYW1ldGVycwBHZXRHZXRNZXRob2QARmllbGRJbmZvAEdldEZpZWxkAGdldF9CYXNlVHlwZQBnZXRfQ2FuV3JpdGUAR2V0U2V0TWV0aG9kAFNldFZhbHVlAFRvU3RyaW5nAEFwcERvbWFpbgBnZXRfQ3VycmVudERvbWFpbgBBc3NlbWJseQBHZXRBc3NlbWJsaWVzAEdldE1ldGhvZHMAZ2V0X0lubmVyRXhjZXB0aW9uAGdldF9GdWxsTmFtZQBnZXRfTWVzc2FnZQBNaW5WYWx1ZQAAAHFbAFMAQQBNACAARABvAHAAcABlAGwAZwBhAG4AZwBlAHIAIABEAGUAdABlAGMAdABvAHIAXQAgAEwAbwBhAGQAZQBkACAAdgAwAC4AMgAuADAAIABiAHkAIABjAGgAYQBkAGkANwBiAGEAcgBrAC4AAIDJWwBTAEEATQAgAEQAbwBwAHAAZQBsAGcAYQBuAGcAZQByACAARABlAHQAZQBjAHQAbwByAF0AIABEAGUAdABlAGMAdABpAG8AbgA6ACAAbgBhAHQAaQB2AGUAIABTAHQAbwByAGUAQgByAG8AdwBzAGUAQgBlAGgAYQB2AGkAbwB1AHIALgBpAHMARABvAHAAcABlAGwAZwBhAG4AZwBlAHIAIAArACAAcAByAGUAZgBhAGIAIABmAGEAbABsAGIAYQBjAGsALgAAdVsAUwBBAE0AIABEAG8AcABwAGUAbABnAGEAbgBnAGUAcgAgAEQAZQB0AGUAYwB0AG8AcgBdACAAVwBhAHIAbgBpAG4AZwA6ACAARABPAFAAUABFAEwARwBBAE4ARwBFAFIAIABEAEUAVABFAEMAVABFAEQAAIDNWwBTAEEATQAgAEQAbwBwAHAAZQBsAGcAYQBuAGcAZQByACAARABlAHQAZQBjAHQAbwByAF0AIAB2ADAALgAyAC4AMAAgAHIAZQBhAGQAcwAgAHQAaABlACAAbABpAHYAZQAgAE4AUABDAC8AZAByAGkAdgBlAHIAIABTAHQAbwByAGUAQgByAG8AdwBzAGUAQgBlAGgAYQB2AGkAbwB1AHIALgBpAHMARABvAHAAcABlAGwAZwBhAG4AZwBlAHIAIABmAGwAYQBnAC4AAGVbAFMAQQBNACAARABvAHAAcABlAGwAZwBhAG4AZwBlAHIAIABEAGUAdABlAGMAdABvAHIAXQAgAEQATwBQAFAARQBMAEcAQQBOAEcARQBSACAARABFAFQARQBDAFQARQBEAC4AAAt3AGkAZAB0AGgAAA1oAGUAaQBnAGgAdAAAEWYAbwBuAHQAUwBpAHoAZQAAK0QATwBQAFAARQBMAEcAQQBOAEcARQBSACAARABFAFQARQBDAFQARQBEAAArVQBuAGkAdAB5AEUAbgBnAGkAbgBlAC4AUgBlAHMAbwB1AHIAYwBlAHMAABVJAGwAMgBDAHAAcAAuAE4AcABjAAA3SQBsADIAQwBwAHAALgBTAHQAbwByAGUAQgByAG8AdwBzAGUAQgBlAGgAYQB2AGkAbwB1AHIAACVVAG4AaQB0AHkARQBuAGcAaQBuAGUALgBDAGEAbQBlAHIAYQAAH1UAbgBpAHQAeQBFAG4AZwBpAG4AZQAuAFIAYQB5AAAnVQBuAGkAdAB5AEUAbgBnAGkAbgBlAC4AUABoAHkAcwBpAGMAcwAALVUAbgBpAHQAeQBFAG4AZwBpAG4AZQAuAFIAYQB5AGMAYQBzAHQASABpAHQAAEdVAG4AaQB0AHkARQBuAGcAaQBuAGUALgBRAHUAZQByAHkAVAByAGkAZwBnAGUAcgBJAG4AdABlAHIAYQBjAHQAaQBvAG4AAB9VAG4AaQB0AHkARQBuAGcAaQBuAGUALgBHAFUASQAAKVUAbgBpAHQAeQBFAG4AZwBpAG4AZQAuAEcAVQBJAFMAdAB5AGwAZQAAIVUAbgBpAHQAeQBFAG4AZwBpAG4AZQAuAFIAZQBjAHQAACNVAG4AaQB0AHkARQBuAGcAaQBuAGUALgBDAG8AbABvAHIAACVVAG4AaQB0AHkARQBuAGcAaQBuAGUALgBTAGMAcgBlAGUAbgAALVUAbgBpAHQAeQBFAG4AZwBpAG4AZQAuAFQAZQB4AHQAQQBuAGMAaABvAHIAACtVAG4AaQB0AHkARQBuAGcAaQBuAGUALgBGAG8AbgB0AFMAdAB5AGwAZQAADUkAZwBuAG8AcgBlAAAPQwBvAGwAbABpAGQAZQAAW1sAUwBBAE0AIABEAG8AcABwAGUAbABnAGEAbgBnAGUAcgAgAEQAZQB0AGUAYwB0AG8AcgBdACAAUgB1AG4AdABpAG0AZQAgAHIAZQBzAG8AbAB2AGUAZAAuAABpWwBTAEEATQAgAEQAbwBwAHAAZQBsAGcAYQBuAGcAZQByACAARABlAHQAZQBjAHQAbwByAF0AIABSAHUAbgB0AGkAbQBlACAAcgBlAHMAbwBsAHYAZQAgAGYAYQBpAGwAZQBkADoAIAAAHWkAcwBEAG8AcABwAGUAbABnAGEAbgBnAGUAcgAADXAAcgBlAGYAYQBiAABxWwBTAEEATQAgAEQAbwBwAHAAZQBsAGcAYQBuAGcAZQByACAARABlAHQAZQBjAHQAbwByAF0AIABEAG8AcABwAGUAbABnAGEAbgBnAGUAcgAgAGMAYQB0AGEAbABvAGcAIAByAGUAYQBkAHkAOgAgAAAXIABwAHIAZQBmAGEAYgAoAHMAKQAuAABbWwBTAEEATQAgAEQAbwBwAHAAZQBsAGcAYQBuAGcAZQByACAARABlAHQAZQBjAHQAbwByAF0AIAAgACAARABvAHAAcABlAGwAIABwAHIAZQBmAGEAYgA6ACAAAHNbAFMAQQBNACAARABvAHAAcABlAGwAZwBhAG4AZwBlAHIAIABEAGUAdABlAGMAdABvAHIAXQAgAEQAbwBwAHAAZQBsACAAYwBhAHQAYQBsAG8AZwAgAGIAdQBpAGwAZAAgAGYAYQBpAGwAZQBkADoAIAAAE3QAcgBhAG4AcwBmAG8AcgBtAAARcABvAHMAaQB0AGkAbwBuAAAPZgBvAHIAdwBhAHIAZAAAEWMAbwBsAGwAaQBkAGUAcgAAEWQAaQBzAHQAYQBuAGMAZQAAE2kAcwBUAHIAaQBnAGcAZQByAAAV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");
		AddBackend("blood", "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eXBlAF9yZXNvdXJjZXNUeXBlAF9zcGlsbFR5cGUAU3lzdGVtLlJlZmxlY3Rpb24ATWV0aG9kSW5mbwBfY2xlYW5ScGMAU3lzdGVtLkNvbGxlY3Rpb25zLkdlbmVyaWMARGljdGlvbmFyeWAyAF9maXJzdFNlZW4AU3lzdGVtLkNvcmUASGFzaFNldGAxAF9oYW5kbGVkAExpc3RgMQBfcGVuZGluZ0JhdGNoZXMAX2NsZWFuUmVxdWVzdHMAX2NvbmZpcm1lZFJlbW92ZWQAX2NvbmZpcm1lZFJld2FyZGVkAEdldEZvcmVncm91bmRXaW5kb3cAR2V0V2luZG93VGhyZWFkUHJvY2Vzc0lkAE9uSW5pdGlhbGl6ZU1lbG9uAE9uVXBkYXRlAEVuc3VyZVJ1bnRpbWVSZWFkeQBTY2FuQW5kTWF5YmVDbGVhbgBUcnlDbGVhbkJhdGNoAFZlcmlmeUJhdGNoAElzSWRTdGlsbEFjdGl2ZUNsZWFuYWJsZQBJc0NsZWFuYWJsZUJsb29kU3BpbGwAUHJ1bmVHb25lSWRzAFJlYWRTdG9yZU1vbmV5AEZpbmRPYmplY3RzT2ZUeXBlQWxsAFRvT2JqZWN0QXJyYXkAR2V0U3RhYmxlSWRlbnRpdHkAVHJ5Q29udmVydFBvaW50ZXIARmluZFplcm9BcmdJbnN0YW5jZU1ldGhvZABSZWFkTWVtYmVyAFJlYWRCb29sAFNhZmVOYW1lAFNhZmVTdHJpbmcARmluZExvYWRlZFR5cGUAQXNzZW1ibHkAU2FmZUFzc2VtYmxpZXMAU2FmZU1ldGhvZHMASXNHYW1lRm9yZWdyb3VuZABGb3JtYXRNb25leQBTaWduZWRNb25leQBFeGNlcHRpb24ARmxhdHRlbgAuY3RvcgBWZXJpZnlBdABJZHMAQmVmb3JlTW9uZXkAaFduZABwcm9jZXNzSWQAU3lzdGVtLlJ1bnRpbWUuSW50ZXJvcFNlcnZpY2VzAE91dEF0dHJpYnV0ZQBub3cAc3BpbGxzAGlkcwBiYXRjaAB0YXJnZXRJZABzcGlsbABhY3RpdmVJZHMAdGFyZ2V0VHlwZQBsaW1pdAByYXcAdmFsdWUAdHlwZQBuYW1lAHRhcmdldABmYWxsYmFjawBvYmoAZnVsbE5hbWUAdABleABNZWxvbkluZm9BdHRyaWJ1dGUAU3lzdGVtLlJ1bnRpbWUuQ29tcGlsZXJTZXJ2aWNlcwBDb21waWxhdGlvblJlbGF4YXRpb25zQXR0cmlidXRlAFJ1bnRpbWVDb21wYXRpYmlsaXR5QXR0cmlidXRlAERsbEltcG9ydEF0dHJpYnV0ZQB1c2VyMzIuZGxsAE1lbG9uTG9nZ2VyAE1zZwBnZXRfVXRjTm93AGdldF9Db3VudABnZXRfSXRlbQBvcF9HcmVhdGVyVGhhbk9yRXF1YWwAUmVtb3ZlQXQAb3BfTGVzc1RoYW4AQWRkAG9wX0luZXF1YWxpdHkAb3BfRXF1YWxpdHkAVHJ5R2V0VmFsdWUAc2V0X0l0ZW0AQ29udGFpbnMAb3BfU3VidHJhY3Rpb24ATWV0aG9kQmFzZQBJbnZva2UAUmVtb3ZlAFN5c3RlbS5HbG9iYWxpemF0aW9uAEN1bHR1cmVJbmZvAGdldF9JbnZhcmlhbnRDdWx0dXJlAEludDY0AElGb3JtYXRQcm92aWRlcgBUb1N0cmluZwBTdHJpbmcAQ29uY2F0AEVycm9yAEludDMyAERvdWJsZQBJc05hTgBXYXJuaW5nAFN0cmluZ0NvbXBhcmlzb24ARXF1YWxzAEVudW1lcmF0b3IAR2V0RW51bWVyYXRvcgBLZXlWYWx1ZVBhaXJgMgBnZXRfQ3VycmVudABnZXRfS2V5AE1vdmVOZXh0AElEaXNwb3NhYmxlAERpc3Bvc2UAQ29udmVydABUb0RvdWJsZQBNZW1iZXJJbmZvAGdldF9OYW1lAGdldF9Jc0dlbmVyaWNNZXRob2REZWZpbml0aW9uAFBhcmFtZXRlckluZm8AR2V0UGFyYW1ldGVycwBNYWtlR2VuZXJpY01ldGhvZABTeXN0ZW0uQ29sbGVjdGlvbnMASUVudW1lcmFibGUASUVudW1lcmF0b3IAVG9BcnJheQBHZXRUeXBlAFByb3BlcnR5SW5mbwBHZXRQcm9wZXJ0eQBHZXRWYWx1ZQBUb0ludDMyAE1hdGgATWluAFRvSW50NjQASW50UHRyAGdldF9Jc1N0YXRpYwBJc051bGxPckVtcHR5AEJpbmRpbmdGbGFncwBnZXRfQ2FuUmVhZABHZXRJbmRleFBhcmFtZXRlcnMAR2V0R2V0TWV0aG9kAEZpZWxkSW5mbwBHZXRGaWVsZABnZXRfQmFzZVR5cGUAVG9Cb29sZWFuAEFwcERvbWFpbgBnZXRfQ3VycmVudERvbWFpbgBHZXRBc3NlbWJsaWVzAEdldE1ldGhvZHMAWmVybwBTeXN0ZW0uRGlhZ25vc3RpY3MAUHJvY2VzcwBHZXRDdXJyZW50UHJvY2VzcwBnZXRfSWQAZ2V0X0lubmVyRXhjZXB0aW9uAGdldF9GdWxsTmFtZQBnZXRfTWVzc2FnZQAuY2N0b3IARnJvbU1pbGxpc2Vjb25kcwBNaW5WYWx1ZQAAAACAgVsAUwBBAE0AIABBAHUAdABvACAATQBvAHAAXQAgAEwAbwBhAGQAZQBkACAAdgAwAC4AMgAuADEAIABGAEEAUwBUACAAQgBBAFQAQwBIACAAQQBVAFQATwAgAFQARQBTAFQAIABiAHkAIABjAGgAYQBkAGkANwBiAGEAcgBrAC4AAIDDWwBTAEEATQAgAEEAdQB0AG8AIABNAG8AcABdACAAQQB1AHQAbwBtAGEAdABpAGMAIABCAGwAbwBvAGQAUwBwAGkAbABsACAAYwBsAGUAYQBuAGkAbgBnACAAdQBzAGUAcwAgAHQAaABlACAAZwBhAG0AZQAnAHMAIABuAGEAdABpAHYAZQAgAEkAbAAyAEMAcABwAC4AUwBwAGkAbABsAC4AUgBwAGMAXwBDAE0ARABfAEMAbABlAGEAbgAoACkALgABgN9bAFMAQQBNACAAQQB1AHQAbwAgAE0AbwBwAF0AIABOAG8AIABtAG8AbgBlAHkAIABlAGQAaQB0AHMALgAgAE4AbwAgAG0AYQBuAHUAYQBsACAARABlAHMAdAByAG8AeQAoACkALgAgAEYAcgBlAHMAaAAgAEIAbABvAG8AZABTAHAAaQBsAGwAIABvAGIAagBlAGMAdABzACAAYQByAGUAIABjAGwAZQBhAG4AZQBkACAAaQBuACAAbgBhAHQAaQB2AGUAIABSAFAAQwAgAGIAYQB0AGMAaABlAHMALgAAgLNbAFMAQQBNACAAQQB1AHQAbwAgAE0AbwBwAF0AIABBAHUAdABvACAAYwBsAGUAYQBuAGkAbgBnACAAcABhAHUAcwBlAHMAIAB3AGgAaQBsAGUAIABTAGgAaQBmAHQAIABBAHQAIABNAGkAZABuAGkAZwBoAHQAIABpAHMAIABuAG8AdAAgAHQAaABlACAAZgBvAHIAZQBnAHIAbwB1AG4AZAAgAHcAaQBuAGQAbwB3AC4AAICbWwBTAEEATQAgAEEAdQB0AG8AIABNAG8AcABdACAAVABoAGUAIABvAGwAZAAgAEYAMQAwACAATgBhAHQAaQB2AGUAIABDAGwAZQBhAG4AIABUAGUAcwB0ACAAaQBzACAAbgBvAHQAIAByAGUAcQB1AGkAcgBlAGQAIAB3AGkAdABoACAAdABoAGkAcwAgAGIAdQBpAGwAZAAuAAArVQBuAGkAdAB5AEUAbgBnAGkAbgBlAC4AUgBlAHMAbwB1AHIAYwBlAHMAABlJAGwAMgBDAHAAcAAuAFMAcABpAGwAbAAAG1IAcABjAF8AQwBNAEQAXwBDAGwAZQBhAG4AAICxWwBTAEEATQAgAEEAdQB0AG8AIABNAG8AcABdACAAUgB1AG4AdABpAG0AZQAgAHIAZQBhAGQAeQA6ACAASQBsADIAQwBwAHAALgBTAHAAaQBsAGwALgBSAHAAYwBfAEMATQBEAF8AQwBsAGUAYQBuACgAKQAgAHIAZQBzAG8AbAB2AGUAZAAuACAAQQB1AHQAbwAgAE0AbwBwACAAaQBzACAAYQBjAHQAaQB2AGUALgAAaVsAUwBBAE0AIABBAHUAdABvACAATQBvAHAAXQAgAE4AYQB0AGkAdgBlACAAYQB1AHQAbwAtAGMAbABlAGEAbgAgAGMAYQBsAGwAIABmAGEAaQBsAGUAZAAgAGYAbwByACAAaQBkAD0AAQU6ACAAAHlbAFMAQQBNACAAQQB1AHQAbwAgAE0AbwBwAF0AIABGAEEAUwBUACAAQgBBAFQAQwBIADoAIABjAGEAbABsAGUAZAAgAG4AYQB0AGkAdgBlACAAUgBwAGMAXwBDAE0ARABfAEMAbABlAGEAbgAoACkAIABvAG4AIAAAbyAAZgByAGUAcwBoACAAYgBsAG8AbwBkACAAcwBwAGkAbABsACgAcwApACAAaQBuACAAdABoAGUAIABzAGEAbQBlACAAcABhAHMAcwAgAHwAIAB0AG8AdABhAGwAUgBlAHEAdQBlAHMAdABzAD0AAB8gAHwAIABiAGUAZgBvAHIAZQBNAG8AbgBlAHkAPQAAAy4AAE1bAFMAQQBNACAAQQB1AHQAbwAgAE0AbwBwAF0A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VgBlAHIAcwBpAG8AbgAAADAALgAwAC4AMAAuADAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAEAAAAwAAADAPwAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=");
		AddBackend("limbs", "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AABfAAAAAAAEAAAAAAAAAAAAAABCAJcAAAAAAAQAAAAAAAAAAAAAAEIAoQIAAAAABAAAAAAAAAAAAAAAQgCgAAAAAAAAAAAAADxNb2R1bGU+AFNoaWZ0QXRNaWRuaWdodEF1dG9MaW1iQ2xlYW5lci5kbGwAQXV0b0xpbWJDbGVhbmVyTW9kAFNoaWZ0QXRNaWRuaWdodEF1dG9MaW1iQ2xlYW5lcgBNZWxvbkxvYWRlcgBNZWxvbk1vZABQcmVmaXgATWF4SG9zdEJhdGNoAE1heENsaWVudEJhdGNoAG1zY29ybGliAFN5c3RlbQBUaW1lU3BhbgBTY2FuSW50ZXJ2YWwARnJlc2hTcGF3bkdyYWNlAFBlckxpbWJEZWxheQBDbGllbnRQZXJMaW1iRGVsYXkAQ2xpZW50Sm9pbkdyYWNlAEJlZm9yZUR1bXBzdGVyRGVsYXkAVmVyaWZ5RGVsYXkARGF0ZVRpbWUAX25leHRTY2FuAF9zZXNzaW9uU2FmZUFmdGVyAF9ydW50aW1lUmVhZHkAX2JvdW5kUGxheWVySWRlbnRpdHkAU3lzdGVtLkNvbGxlY3Rpb25zLkdlbmVyaWMARGljdGlvbmFyeWAyAF9maXJzdFNlZW4AVHlwZQBfcmVzb3VyY2VzVHlwZQBfdHJhc2hUeXBlAF9kdW1wc3RlclR5cGUAX3BsYXllck1hbmFnZXJUeXBlAF90dXRvcmlhbE1hbmFnZXJUeXBlAFN5c3RlbS5SZWZsZWN0aW9uAE1ldGhvZEluZm8AX3RyYXNoUnBjSW50ZXJhY3QAX3RyYXNoUnBjQ21kSW50ZXJhY3QAX2R1bXBzdGVyUnBjSW50ZXJhY3QAX2R1bXBzdGVyUnBjQ21kSW50ZXJhY3QAX3R1dG9yaWFsQ2hlY2tGb3JMaW1ic0RvbmUAX3BsYXllck1hbmFnZXIAX3BsYXllclJlZgBMaXN0YDEAX3F1ZXVlAFN5c3RlbS5Db3JlAEhhc2hTZXRgMQBfdmVyaWZ5SWRzAF9xdWV1ZUluZGV4AF9yZXF1ZXN0ZWQAX3dvcmtmbG93U3RhdGUAX25leHRXb3JrZmxvd1N0ZXAAR2V0Rm9yZWdyb3VuZFdpbmRvdwBHZXRXaW5kb3dUaHJlYWRQcm9jZXNzSWQAT25Jbml0aWFsaXplTWVsb24AT25VcGRhdGUARW5zdXJlUnVudGltZVJlYWR5AFRyeVN0YXJ0QXV0b21hdGljV29ya2Zsb3cAUHJvY2Vzc1dvcmtmbG93AFJlY2hlY2tUdXRvcmlhbExpbWJzAFZlcmlmeVJlcXVlc3RlZE9iamVjdHMARmluZExvY2FsUGxheWVyTWFuYWdlcgBSZXNvbHZlTG9jYWxQbGF5ZXJSZWYASXNQbGF5ZXJSZWYARmluZEFjdGl2ZUR1bXBzdGVyAElzQWN0aXZlRmxlc2hUcmFzaABIYXNTdGF0ZUF1dGhvcml0eQBJc0FjdGl2ZUNvbXBvbmVudABGaW5kT2JqZWN0c09mVHlwZUFsbABGaW5kT25lUGFyYW1NZXRob2QARmluZExvYWRlZFR5cGUAR2V0TWVtYmVyVmFsdWUAR2V0U3RhYmxlSWRlbnRpdHkAU2FmZU5hbWUAU2FmZVBhdGgAVG9Cb29sAERlc2NyaWJlAE1ldGhvZFNpZ25hdHVyZQBFeGNlcHRpb24ARmxhdHRlbgBJc0dhbWVGb3JlZ3JvdW5kAC5jdG9yAGhXbmQAcHJvY2Vzc0lkAFN5c3RlbS5SdW50aW1lLkludGVyb3BTZXJ2aWNlcwBPdXRBdHRyaWJ1dGUAbm93AHBsYXllck1hbmFnZXIAdmFsdWUAdHJhc2gAbmV0d29ya0JlaGF2aW91cgBjb21wb25lbnQAdHlwZQBtYXgAbmFtZQBwYXJhbWV0ZXJGdWxsTmFtZQBmdWxsTmFtZQBvYmoAZmFsbGJhY2sAbWV0aG9kAGV4AE1lbG9uSW5mb0F0dHJpYnV0ZQBTeXN0ZW0uUnVudGltZS5Db21waWxlclNlcnZpY2VzAENvbXBpbGF0aW9uUmVsYXhhdGlvbnNBdHRyaWJ1dGUAUnVudGltZUNvbXBhdGliaWxpdHlBdHRyaWJ1dGUARGxsSW1wb3J0QXR0cmlidXRlAHVzZXIzMi5kbGwATWVsb25Mb2dnZXIATXNnAGdldF9VdGNOb3cAb3BfR3JlYXRlclRoYW5PckVxdWFsAG9wX0xlc3NUaGFuAEFkZABvcF9FcXVhbGl0eQBvcF9JbmVxdWFsaXR5AEVtcHR5VHlwZXMAQmluZGluZ0ZsYWdzAEJpbmRlcgBQYXJhbWV0ZXJNb2RpZmllcgBHZXRNZXRob2QAQ2xlYXIATWF4VmFsdWUARnJvbVNlY29uZHMAU3RyaW5nAENvbmNhdABUcnlHZXRWYWx1ZQBzZXRfSXRlbQBvcF9TdWJ0cmFjdGlvbgBnZXRfQ291bnQAQ29udGFpbnMARW51bWVyYXRvcgBHZXRFbnVtZXJhdG9yAEtleVZhbHVlUGFpcmAyAGdldF9DdXJyZW50AGdldF9LZXkATW92ZU5leHQASURpc3Bvc2FibGUARGlzcG9zZQBnZXRfSXRlbQBSZW1vdmUAU3lzdGVtLkdsb2JhbGl6YXRpb24AQ3VsdHVyZUluZm8AZ2V0X0ludmFyaWFudEN1bHR1cmUASW50MzIASUZvcm1hdFByb3ZpZGVyAFRvU3RyaW5nAE9iamVjdABNZXRob2RCYXNlAEludm9rZQBJbnQ2NABXYXJuaW5nAFN0cmluZ0NvbXBhcmlzb24ASW5kZXhPZgBHZXRUeXBlAGdldF9GdWxsTmFtZQBFcXVhbHMAR2V0TWV0aG9kcwBNZW1iZXJJbmZvAGdldF9OYW1lAGdldF9Jc0dlbmVyaWNNZXRob2REZWZpbml0aW9uAFBhcmFtZXRlckluZm8AR2V0UGFyYW1ldGVycwBNYWtlR2VuZXJpY01ldGhvZABTeXN0ZW0uQ29sbGVjdGlvbnMASUVudW1lcmFibGUASUVudW1lcmF0b3IAVG9BcnJheQBnZXRfUGFyYW1ldGVyVHlwZQBBcHBEb21haW4AZ2V0X0N1cnJlbnREb21haW4AQXNzZW1ibHkAR2V0QXNzZW1ibGllcwBJc051bGxPckVtcHR5AFByb3BlcnR5SW5mbwBHZXRQcm9wZXJ0eQBHZXRJbmRleFBhcmFtZXRlcnMAR2V0VmFsdWUARmllbGRJbmZvAEdldEZpZWxkAGdldF9CYXNlVHlwZQBDb252ZXJ0AFRvSW50NjQASW50UHRyAEluc2VydABKb2luAFRvQm9vbGVhbgBnZXRfRGVjbGFyaW5nVHlwZQBnZXRfSW5uZXJFeGNlcHRpb24AZ2V0X01lc3NhZ2UAWmVybwBTeXN0ZW0uRGlhZ25vc3RpY3MAUHJvY2VzcwBHZXRDdXJyZW50UHJvY2VzcwBnZXRfSWQALmNjdG9yAEZyb21NaWxsaXNlY29uZHMATWluVmFsdWUAAAAAaVsAUwBBAE0AIABBAHUAdABvACAATABpAG0AYgAgAEMAbABlAGEAbgBlAHIAXQAgAEwAbwBhAGQAZQBkACAAdgAxAC4AMQAuADEAIABiAHkAIABjAGgAYQBkAGkANwBiAGEAcgBrAC4AAICrWwBTAEEATQAgAEEAdQB0AG8AIABMAGkAbQBiACAAQwBsAGUAYQBuAGUAcgBdACAAQQB1AHQAbwBtAGEAdABpAGMAIABuAGEAdABpAHYAZQAgAGwAaQBtAGIAIABjAGwAZQBhAG4AdQBwACAAaQBzACAAZQBuAGEAYgBsAGUAZAAuACAATgBvACAAaABvAHQAawBlAHkAIAByAGUAcQB1AGkAcgBlAGQALgAAgSlbAFMAQQBNACAAQQB1AHQAbwAgAEwAaQBtAGIAIABDAGwAZQBhAG4AZQByAF0AIABIAG8AcwB0ACAAdQBzAGUAcwAgAGQAaQByAGUAYwB0ACAAcwB0AGEAdABlAC0AYQB1AHQAaABvAHIAaQB0AHkAIABSAHAAYwBfAEkAbgB0AGUAcgBhAGMAdAA7ACAAYwBsAGkAZQBuAHQAcwAgAHUAcwBlACAAUgBwAGMAXwBDAE0ARABfAEkAbgB0AGUAcgBhAGMAdAAgAHMAbwAgAHQAaABlACAAaABvAHMAdAAgAHAAZQByAGYAbwByAG0AcwAgAHQAaABlACAAbgBhAHQAaQB2AGUAIABwAGkAYwBrAHUAcAAvAGQAaQBzAHAAbwBzAGEAbAAuAAGAsVsAUwBBAE0AIABBAHUAdABvACAATABpAG0AYgAgAEMAbABlAGEAbgBlAHIAXQAgAEYAbwByAGUAZwByAG8AdQBuAGQALQBvAG4AbAB5ACwAIAAzADAAMAAgAG0AcwAgAHMAYwBhAG4AIABpAG4AdABlAHIAdgBhAGwALAAgADYANQAwACAAbQBzACAAZgByAGUAcwBoAC0AcwBwAGEAdwBuACAAZwByAGEAYwBlAC4AAYEvWwBTAEEATQAgAEEAdQB0AG8AIABMAGkAbQBiACAAQwBsAGUAYQBuAGUAcgBdACAAQwBsAGkAZQBuAHQAIABqAG8AaQBuACAAcwBhAGYAZQB0AHkAOgAgAHcAYQBpAHQAcwAgADgAIABzAGUAYwBvAG4AZABzACAAYQBmAHQAZQByACAAdABoAGUAIABsAG8AYwBhAGwAIABuAGUAdAB3AG8AcgBrACAAcABsAGEAeQBlAHIAIABiAGUAYwBvAG0AZQBzACAAcgBlAGEAZAB5ACwAIAB0AGgAZQBuACAAcAByAG8AYwBlAHMAcwBlAHMAIABhAHQAIABtAG8AcwB0ACAANgAgAGwAaQBtAGIAcwAgAHAAZQByACAAUgBQAEMAIABiAGEAdABjAGgALgAAgPdbAFMAQQBNACAAQQB1AHQAbwAgAEwAaQBtAGIAIABDAGwAZQBhAG4AZQByAF0AIABOAG8AIABVAG4AaQB0AHkAIABEAGUAcwB0AHIAbwB5ACgAKQAsACAAbgBvACAAUgBwAGMAXwBDAE0ARABfAEQAZQBzAHQAcgBvAHkASQB0AHMAZQBsAGYAKAApACwAIABuAG8AIABtAG8AbgBlAHkAIABlAGQAaQB0AHMALAAgAGEAbgBkACAAbgBvACAAZgBvAHIAYwBlAGQAIABvAGIAagBlAGMAdABpAHYAZQAgAGMAbwBtAHAAbABlAHQAaQBvAG4ALgAAgQlbAFMAQQBNACAAQQB1AHQAbwAgAEwAaQBtAGIAIABDAGwAZQBhAG4AZQByAF0AIABJAGYAIABUAHUAdABvAHIAaQBhAGwATQBhAG4AYQBnAGUAcgAgAGkAcwAgAGEAYwB0AGkAdgBlACwAIAB0AGgAZQAgAG0AbwBkACAAbwBuAGwAeQAgAGMAYQBsAGwAcwAgAEMAaABlAGMAawBGAG8AcgBMAGkAbQBiAHMARABvAG4AZQAoACkAIABzAG8AIAB0AGgAZQAgAGcAYQBtAGUAIAByAGUALQBlAHYAYQBsAHUAYQB0AGUAcwAgAGkAdABzACAAbwB3AG4AIABzAHQAYQB0AGUALgABK1UAbgBpAHQAeQBFAG4AZwBpAG4AZQAuAFIAZQBzAG8AdQByAGMAZQBzAAAZSQBsADIAQwBwAHAALgBUAHIAYQBzAGgAAB9JAGwAMgBDAHAAcAAuAEQAdQBtAHAAcwB0AGUAcgAAKUkAbAAyAEMAcABwAC4AUABsAGEAeQBlAHIATQBhAG4AYQBnAGUAcgAALUkAbAAyAEMAcABwAC4AVAB1AHQAbwByAGkAYQBsAE0AYQBuAGEAZwBlAHIAABlSAHAAYwBfAEkAbgB0AGUAcgBhAGMAdAAALUkAbAAyAEMAcABwAEYAdQBzAGkAbwBuAC4AUABsAGEAeQBlAHIAUgBlAGYAACFSAHAAYwBfAEMATQBEAF8ASQBuAHQAZQByAGEAYwB0AAAjQwBoAGUAYwBrAEYAbwByAEwAaQBtAGIAcwBEAG8AbgBlAABpWwBTAEEATQAgAEEAdQB0AG8AIABMAGkAbQBiACAAQwBsAGUAYQBuAGUAcgBdACAAUgB1AG4AdABpAG0AZQAgAHIAZQBhAGQAeQAuACAATABvAGMAYQBsACAAcABsAGEAeQBlAHIAPQAAFyAAUABsAGEAeQBlAHIAUgBlAGYAPQAAAy4AAGVbAFMAQQBNACAAQQB1AHQAbwAgAEwAaQBtAGIAIABDAGwAZQBhAG4AZQByAF0AIABSAGUAcwBvAGwAdgBlAGQAIABoAG8AcwB0ACAAbABpAG0AYgAgAHIAbwB1AHQAZQA6ACAAAGlbAFMAQQBNACAAQQB1AHQAbwAgAEwAaQBtAGIAIABDAGwAZQBhAG4AZQByAF0AIABSAGUAcwBvAGwAdgBlAGQAIABjAGwAaQBlAG4AdAAgAGwAaQBtAGIAIAByAG8AdQB0AGUAOgAgAABtWwBTAEEATQAgAEEAdQB0AG8AIABMAGkAbQBiACAAQwBsAGUAYQBuAGUAcgBdACAAUgBlAHMAbwBsAHYAZQBkACAAaABvAHMAdAAgAGQAdQBtAHAAcwB0AGUAcgAgAHIAbwB1AHQAZQA6ACAAAHFbAFMAQQBNACAAQQB1AHQAbwAgAEwAaQBtAGIAIABDAGwAZQBhAG4AZQByAF0AIABSAGUAcwBvAGwAdgBlAGQAIABjAGwAaQBlAG4AdAAgAGQAdQBtAHAAcwB0AGUAcgAgAHIAbwB1AHQAZQA6ACAAADFbAFMAQQBNACAAQQB1AHQAbwAgAEwAaQBtAGIAIABDAGwAZQBhAG4AZQByAF0AIAAAeUgATwBTAFQAIABzAHQAYQByAHQAdQBwACAAcwBhAGYAZQB0AHkAIABhAHIAbQBlAGQAOgAgAHcAYQBpAHQAaQBuAGcAIAAyACAAcwBlAGMAbwBuAGQAcwAgAGIAZQBmAG8AcgBlACAAYwBsAGUAYQBuAHUAcAAuAACAgUMATABJAEUATgBUACAASgBPAEkATgAgAFMAQQBGAEUAVABZACAAYQByAG0AZQBkADoAIAB3AGEAaQB0AGkAbgBnACAAOAAgAHMAZQBjAG8AbgBkAHMAIABiAGUAZgBvAHIAZQAgAGMAbABlAGEAbgB1AHAAIABSAFAAQwBzAC4AAICdWwBTAEEATQAgAEEAdQB0AG8AIABMAGkAbQBiACAAQwBsAGUAYQBuAGUAcgBdACAAQQBVAFQATwA6ACAAcwB0AGEAcgB0AGkAbgBnACAAbgBhAHQAaQB2AGUAIABwAGkAYwBrAHUAcAAvAGQAaQBzAHAAbwBzAGEAbAAgAHQAcgBhAG4AcwBhAGMAdABpAG8AbgAgAGYAbwByACAAACMgAGYAbABlAHMAaAAgAG8AYgBqAGUAYwB0ACgAcwApAC4AADNDAEwASQBFAE4AVAAgAGMAbwBtAG0AYQBuAGQAIABwAGkAYwBrAHUAcAAgAFIAUABDAAAtSABPAFMAVAAgAG4AYQB0AGkAdgBlACAAcABpAGMAawB1AHAAIABSAFAAQwAADyAALQA+ACAAaQBkAD0AAQ0gAG4AYQBtAGUAPQAAc1sAUwBBAE0AIABBAHUAdABvACAATABpAG0AYgAgAEMAbABlAGEAbgBlAHIAXQAgAFQAcgBhAHMAaAAuAFIAcABjAF8ASQBuAHQAZQByAGEAYwB0ACAAZgBhAGkAbABlAGQAIABmAG8AcgAgAGkAZAA9AAAFOgAgAACAz1sAUwBBAE0AIABBAHUAdABvACAATABpAG0AYgAgAEMAbABlAGEAbgBlAHIAXQAgAE4AbwAgAGEAYwB0AGkAdgBlACAARAB1AG0AcABzAHQAZQByACAAaQBuAHMAdABhAG4AYwBlACAAdwBhAHMAIABmAG8AdQBuAGQAIABmAG8AcgAgAHQAaABlACAAZABpAHMAcABvAHMAYQBsACAAaABhAGwAZgAgAG8AZgAgAHQAaABlACAAdAByAGEAbgBzAGEAYwB0AGkAbwBuAC4AADdDAEwASQBFAE4AVAAgAGMAbwBtAG0AYQBuAGQAIABkAHUAbQBwAHMAdABlAHIAIABSAFAAQwAAMUgATwBTAFQAIABuAGEAdABpAHYAZQAgAGQAdQBtAHAAcwB0AGUAcgAgAFIAUABDAAAdIABzAGUAbgB0ACAAbwBuAGMAZQAgAC0APgAgAAFtWwBTAEEATQAgAEEAdQB0AG8AIABMAGkAbQBiACAAQwBsAGUAYQBuAGUAcgBdACAARAB1AG0AcABzAHQAZQByAC4AUgBwAGMAXwBJAG4AdABlAHIAYQBjAHQAIABmAGEAaQBsAGUAZAA6ACAAAICZWwBTAEEATQAgAEEAdQB0AG8AIABMAGkAbQBiACAAQwBsAGUAYQBuAGUAcgBdACAAVAB1AHQAbwByAGkAYQBsAE0AYQBuAGEAZwBlAHIALgBDAGgAZQBjAGsARgBvAHIATABpAG0AYgBzAEQAbwBuAGUAKAApACAAcgBlAGMAaABlAGMAawAgAGYAYQBpAGwAZQBkADoAIAAAgPtbAFMAQQBNACAAQQB1AHQAbwAgAEwAaQBtAGIAIABDAGwAZQBhAG4AZQByAF0AIABUAHUAdABvAHIAaQBhAGwAIABzAGEAZgBlAHQAeQA6ACAAYQBzAGsAZQBkACAAYQBjAHQAaQB2AGUAIABUAHUAdABvAHIAaQBhAGwATQBhAG4AYQBnAGUAcgAgAHQAbwAgAEMAaABlAGMAawBGAG8AcgBMAGkAbQBiAHMARABvAG4AZQAoACkAOwAgAG8AYgBqAGUAYwB0AGkAdgBlACAAcwB0AGEAdABlACAAdwBhAHMAIABuAG8AdAAgAGYAbwByAGMAZQBkAC4AAGdbAFMAQQBNACAAQQB1AHQAbwAgAEwAaQBtAGIAIABDAGwAZQBhAG4AZQByAF0AIABWAEUAUgBJAEYAWQA6ACAAcABpAGMAawB1AHAAUgBwAGMAUgBlAHEAdQBlAHMAdABlAGQAPQAAKSAAcgBlAG0AbwB2AGUAZABPAHIARABlAHMAcABhAHcAbgBlAGQAPQAAGyAAcwB0AGkAbABsAEEAYwB0AGkAdgBlAD0AAID7WwBTAEEATQAgAEEAdQB0AG8AIABMAGkAbQBiACAAQwBsAGUAYQBuAGUAcgBdACAAUgBFAFMAVQBMAFQAOgAgAGEAdQB0AG8AbQBhAHQAaQBjACAAbgBhAHQAaQB2AGUAIABwAGkAYwBrAHUAcAAvAGQAaQBzAHAAbwBzAGEAbAAgAHcAbwByAGsAZgBsAG8AdwAgAHIAZQBtAG8AdgBlAGQAIABmAGwAZQBzAGgAIABvAGIAagBlAGMAdABzACAAdwBpAHQAaABvAHUAdAAgAGQAaQByAGUAYwB0ACAAZABlAHMAdAByAG8AeQAgAGMAYQBsAGwAcwAuAACBJVsAUwBBAE0AIABBAHUAdABvACAATABpAG0AYgAgAEMAbABlAGEAbgBlAHIAXQAgAFIARQBTAFUATABUADoAIABuAG8AIAByAGUAcQB1AGUAcwB0AGUAZAAgAGYAbABlAHMAaAAgAG8AYgBqAGUAYwB0AHMAIAB3AGUAcgBlACAAYwBvAG4AZgBpAHIAbQBlAGQAIAByAGUAbQBvAHYAZQBkAC4AIABTAGUAbgBkACAATABhAHQAZQBzAHQALgBsAG8AZwA7ACAAdABoAGUAIABSAFAAQwAgAG0AYQB5ACAAcgBlAHEAdQBpAHIAZQAgAGEAZABkAGkAdABpAG8AbgBhAGwAIABoAGUAbABkAC0AYgBhAGcAIABzAHQAYQB0AGUALgABI0gAYQBzAEkAbgBwAHUAdABBAHUAdABoAG8AcgBpAHQAeQAAD18AUABsAGEAeQBlAHIAAA1SAHUAbgBuAGUAcgAAF0wAbwBjAGEAbABQAGwAYQB5AGUAcgAADU8AYgBqAGUAYwB0AAAdSQBuAHAAdQB0AEEAdQB0AGgAbwByAGkAdAB5AAAdUwB0AGEAdABlAEEAdQB0AGgAbwByAGkAdAB5AAAdUwB0AG8AcgBlAC8ARAB1AG0AcABzAHQAZQByAAATRgBsAGUAcwBoAEgAZQBhAGQAABNGAGwAZQBzAGgATABpAG0AYgAAFUYAbABlAHMAaABUAG8AcgBzAG8AACNIAGEAcwBTAHQAYQB0AGUAQQB1AHQAaABvAHIAaQB0AHkAABVnAGEAbQBlAE8AYgBqAGUAYwB0AAAlaQBzAEEAYwB0AGkAdgBlAEEAbgBkAEUAbgBhAGIAbABlAGQAACNhAGMAdABpAHYAZQBJAG4ASABpAGUAcgBhAHIAYwBoAHkAAClGAGkAbgBkAE8AYgBqAGUAYwB0AHMATwBmAFQAeQBwAGUAQQBsAGwAAHFbAFMAQQBNACAAQQB1AHQAbwAgAEwAaQBtAGIAIABDAGwAZQBhAG4AZQByAF0AIABGAGkAbgBkAE8AYgBqAGUAYwB0AHMATwBmAFQAeQBwAGUAQQBsAGwAIABmAGEAaQBsAGUAZAAgAGYAbwByACAAABtHAGUAdABJAG4AcwB0AGEAbgBjAGUASQBEAAAPUABvAGkAbgB0AGUAcgAACW4AYQBtAGUAABM8AHUAbgBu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AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAYAAADAAAAKAyAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA==");
		AddBackend("restock", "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aQAAAAIAAAADAAAALwAAAAEAAAACAAAAAgAAAAEAAAADAAAAAQAAAAAACgABAAAAAAAGAF0AUQAKAHYAbwAKAJ0AbwAKAEUBbwAKANQBwgEKAHYDbwAKACoHwgEKAAoK7wkKAAILbwAKAHsLXAsGALsMUQAKAO4MzgwKAA4NzgwKADwNXAsGAFoNUQAKANYNwQ0KAPcNbwAKAP0NbwAKABYObwAKADwOwgEKAGIObwAKAGoObwAKAJkObwAKALIOwgEKAMkOwgEKAO8OwgEKAE8PbwAKAGYPbwAKAIwPbwAKAJcPbwAKABgQBRAKACQQBRAKAFMQbwAKAJsQwgEKAKIQwgEKALQQBRAKAMMQwgEKADgRwgEKAGYRbwAKAIIRwgEKAMsRbwAOAOoR1xEAAAAAAQAAAAAAAQABAAEBEAAeADEABQABAAEAAwEQAEUAAAAJAE8APgBRgH0ACgBRgH8ARAAxAKYATAAxALMATAAxAMAATAAxAM4ATAAxAOgATAAxAAIBTAAxABoBTAAxACwBTAARAEABUAABAEoBVAABAFgBVAABAG0BVAABAH4BVAABAI8BVAABAKQBVAABALABVAABAN8BWAABAOsBWAABAPoBWAABAAgCWAABABkCWAABADACWAABAEYCWAABAF0CWAABAHQCWAABAIUCWAABAJ0CWAABALMCWAABAM8CWAABAOYCWAABAAADWAABACADXAABACgDXwABADcDXAABAEgDXwABAFgDXwABAGUDRAABAH8DYgABAIgDYgABAJMDXwABAKEDYgABALADXAABALsDXAABAMsDRAABANwDRAABAO4DCgABAP4DXwABAAwEXwABABcERAABACYEXwABADQEYgABAEgEXwABAFsEXwABAHUEYgABAI8EYgABAKoEYgABAMUEYgABAOEERAABAPgERAABAAwFXwABACIFXAABADcFRAABAE0FRAABAGcFYgABAH0FXwABAJYFXwABAK0FXwABAMQFRAABANYFRAABAO0FYgABAAMGYgABABwGXwABADMGYgABAE8GYgABAGwGRAABAIoGRAAGACsLXAAGADELXAAGADYLRAAGAEMLCgAAAAAAgACRIKgGZgABAAAAAACAAJEgvAZqAAEAUCAAAAAAxgDVBnEAAwD8IAAAAADGAOcGcQADAAgkAAAAAIEA8AZ1AAMACCgAAAAAgQADB3EAAwDwKAAAAACBABkHeQADAJQpAAAAAIEANQeBAAYAnCoAAAAAkQA+B4kACADcLgAAAACRAE8HkgALACgvAAAAAIEAVgeaAA4AZDEAAAAAgQBwB6AADwAgMgAAAACBAIkHoAAQAEwzAAAAAIEAnAelABEAyDMAAAAAgQCxB6AAEgAsNQAAAACBAMcHpQATAFA1AAAAAIEA4geaABQAaDcAAAAAgQD+B6oAFQDwNwAAAACBABQIrgAVAOg7AAAAAIEAKwi2ABkArD0AAAAAgQBRCL4AHQB8PwAAAACBAHQIvgAfAPA/AAAAAIEAjgiaACEAvEIAAAAAgQCsCMQAIgDQQgAAAACBALoIpQAjAPRCAAAAAIEA0QjEACQA4EMAAAAAgQDlCMkAJQC8RAAAAACBAP4IzwAnAPBFAAAAAIEAEQnJACcAjEYAAAAAgQApCdQAKQCERwAAAACBADUJyQAtAIhJAAAAAIEASwneAC8A/EkAAAAAgQBhCckAMQAETAAAAACBAHkJyQAzAJxOAAAAAIEAkgmaADUAfFAAAAAAgQCoCeQANgDgUAAAAACBALQJ6wA4AExSAAAAAJEAyQnzADoAFFMAAAAAkQDdCf4APgBgUwAAAACRABEKAwE/ANxTAAAAAJEAHgoMAUAA2FQAAAAAkQA6ChIBQgDYVQAAAACRAEoKDAFEAGRWAAAAAJEAVwoYAUYACFgAAAAAkQBjCh8BSQDgWAAAAACRAHIKJQFLALxZAAAAAJEAggosAU4AOFoAAAAAkQCPCjIBUADIWgAAAACRAJsKOQFTAGxbAAAAAJEAogo/AVUAxFsAAAAAkQCxCkUBVgAYXAAAAACRAL8KUAFZAJxcAAAAAJEA2gpZAVwA0FwAAAAAkQDmCgwBXQAIXQAAAACRAOwKYQFfAEBdAAAAAJEA9AosAWEAeF0AAAAAkQD7CmcBYwAEXgAAAACRAAwLbAFkAGBeAAAAAJEAFAtyAWUAXF8AAAAAhhglC3EAZQC0XgAAAACRGAsSeAVlACZgAAAAAIYYJQtxAGUAAAABAE0LAgACAFILAAABAIgLAAACAI0LAAADAJILAAABAJoLAAACAJILAAABAKMLAAACAK4LAAADALULAAABAMYLAAACAMsLAAADANELAAABANoLAAABAN4LAAABAOULAAABAOwLAAABAN4LAAABAOwLAAABANoLAAABAOwLAAACAPALAAADAPkLAAAEAAIMAAABAOwLAAACAA0MAAADABMMAAAEAN4LAAABAOwLAAACAN4LAAABAOwLAAACAN4LAAABANoLAAABAOwLAAABAOwLAAABAOwLAAABAOwLAAACABoMAAABAOwLAAACACgMAAABAOwLAAACADMMAAADAD8MAAAEANoLAAABAOwLAAACAPALAAABAOwLAAACAEYMAAABAOwLAAACAFMMAAABAOwLAAACAPALAAABANoLAAABANoLAAACAF0MAAABAGUMAAACAGoMAAABAG4MAgACAHgMAgADAHoMAgAEAHwMAAABAG4MAAABAH4MAAABAIQMAAACAFMMAAABAIgMAAACAIoMAAABAIwMAAACAJAMAAABAIwMAAACAMsLAAADAH4MAAABAIwMAAACAMsLAAABAJcMAAACAIgLAAADAH4MAAABAJsMAAACAKYMAAABAIwMAAACAMsLAAADANELAAABAJcMAAACAIgLAAABAK0MAAABAGUMAAACAIgLAAADAMYLAAABAGUMAAACAIgLAAADAI0LAAABALYMAAABAH4MAAACANELAAABAH4MAAACANELAAABAH4MAAACANELAAABAJcMAAABALgMUQAlC3EAWQAlC3YBYQAlC4ABaQAlC3EAcQAlC6AAeQBmDYUBMQBqDYoBMQB1DY8BMQCBDZcBMQCFDWIAMQCODY8BMQCcDZ4BGQCrDacBgQDiDasBiQANDrABmQAdDrYBmQAdDr0BeQAkDoUBMQAsDsMBIQBWDtsBKQBWDuMBIQB8DusBIQCODvIBuQCjDv0BIQC/DgUCyQDUDhcCIQCODdsByQDmDhwCmQCODSACOQD9DiYCmQAdDiwC0QALDxcCIQAdD0AC0QDmDhwCmQAuDxwCmQA/D0YCOQBID0sC2QAlC6AAOQBWDmUCmQBWDiACmQAdDm0C4QBuD4YCMQBWDo8BGQB2D5EC6QCRD5kC8QANDrABMQB2D48BmQCeDxwC6QCvD7QCKQCODeMBqQANDhwCDACzD6oA6QC9D7QCDADBDzQDIQDKD6YDOQDVD3UAKQDzD64DDAAlC3EA+QAwELYDAQE+ELwDDACBDcADAQFKEHUACQFfEHEADABnEMYDIQBvEBwCFAAlC3EAFACBDcADFACzD6oAFADBDzQDEQB8EBIBEQCMEKUAEQCTEBcCIQC/DiYEIQG6EFIEIQDQEFgEKQGODWEEKQHcEHUAKQHpECYC4QD8EGsEKQEHERcCKQEYEXQEKQEhEUsCmQAqEbEEIQBCEbYEMQGODb8EMQFLERcCMQEYEckEIQBZERcCMQEhEegEOQFwEfkEOQGLEf8EQQGTEAYF4QCZETUF4QCiEUAF4QANDksFSQCsEVgFSQC/ERwCSQCTEBcCSQHSEWMFSQFWDmYFUQHyEWwFUQEEEqoAGQASEnwFCQAlC3EAEQAlC3EADgAEAA0ACAAIAEcALgATAIIFLgAbAOQFLgAjAO0FyQH3AQ0CNAJSAnMCjQKeAq4CugLHAtIC7QL5AggDDQMeAyUDOgNOA1UDXANtA3QDjAOaA8wD7QP2A/sDEgQ4BEQEfAScBM8E3QTtBA0FGQUiBS8FPAVHBVIFXQVyBU8NLgMMBAABAwCoBgEAAAEFALwGAQAEgAAAAAAAAAAAAAAAAAAAAAAsDQAAAAAAAAAAAAAAAAAAAABRAAAAAAAEAAAAAAAAAAAAAAABAGYAAAAAAAQAAAAAAAAAAAAAAAEAbwAAAAAAAwACAAAAADxNb2R1bGU+AEF1dG9TaGVsZkZpbGxlci5kbGwAQXV0b1NoZWxmRmlsbGVyTW9kAEF1dG9TaGVsZkZpbGxlclYwNDQAU2hlbGZUYXJnZXQATWVsb25Mb2FkZXIATWVsb25Nb2QAbXNjb3JsaWIAU3lzdGVtAE9iamVjdABQAEVtcHR5SGFuZFN0YWJsZVBhc3Nlc1JlcXVpcmVkAFRpbWVTcGFuAFNjYW5JbnRlcnZhbABQZXJJdGVtRGVsYXkAVmVyaWZ5VGltZW91dABDbGllbnRQaWNrdXBDb25maXJtV2luZG93AENsaWVudFBpY2t1cFNldHRsZVRpbWVvdXQAQ2xpZW50UGlja3VwU2V0dGxlQ2hlY2sARW1wdHlIYW5kTGF0Y2hNYXgARW1wdHlIYW5kTGF0Y2hDaGVjawBTZWxmAFR5cGUAcmVzb3VyY2VzVHlwZQBpbnZlbnRvcnlNYW5hZ2VyVHlwZQByZXN0b2NrU2hlbGZUeXBlAHNoZWxmTWFuYWdlclR5cGUAc2hlbGZJdGVtTWFuYWdlclR5cGUAaGFybW9ueVR5cGUAaGFybW9ueU1ldGhvZFR5cGUAU3lzdGVtLlJlZmxlY3Rpb24ATWV0aG9kSW5mbwBzaGVsZkFkZFJwYwBzaGVsZlJlY2FsY1JwYwBjaGFuZ2VTdG9yYWdlAGNoYW5nZVN0b3JhZ2VScGMAY2hhbmdlU3RvcmFnZUJyb2FkY2FzdAB1cGRhdGVJbnZlbnRvcnlGb3JBbGwAdXBkYXRlSW52ZW50b3J5Rm9ySG9zdAB1cGRhdGVJbnZlbnRvcnlTbG90c1VpAHVucGF1c2VJbnZlbnRvcnkAdXBkYXRlSG9sZGluZ0luZGV4TG9jYWwAdXBkYXRlSG9sZGluZ0luZGV4UnBjAHVwZGF0ZUhvbGRpbmdJbmRleEJyb2FkY2FzdAB1cGRhdGVDdXJJbnZlbnRvcnlTbG90AHVwZGF0ZUN1ckludmVudG9yeVNsb3RScGMAdXBkYXRlQ3VySW52ZW50b3J5U2xvdEJyb2FkY2FzdABoYXJtb255AGhvb2tzSW5zdGFsbGVkAHRyYWNrZWRJbnZlbnRvcnkAY3JhdGVQaWNrdXBTZWVuAGhvbGRpbmdDcmF0ZQBsYXN0SG9sZGluZ0luZGV4AERhdGVUaW1lAG5leHRTY2FuAG5leHRBY3Rpb24Ad2FpdGluZ1ZlcmlmeQB2ZXJpZnlEZWFkbGluZQB2ZXJpZnlTbG90AHZlcmlmeUludmVudG9yeQB2ZXJpZnlTbG90QmVmb3JlAHZlcmlmeVVuaXRzQmVmb3JlAHZlcmlmeVNoZWxmTmFtZQBydW50aW1lTG9nZ2VkAGhvbGRMb2dnZWQAY3JhdGVVbml0c0hpbnQAbm9TaGVsZkxvZ2dlZAByZW1vdGVIb2xkTG9zc1NpbmNlAHN0YWxlUmVib3VuZExvZ2dlZABjbGllbnRQaWNrdXBTZXR0bGVQZW5kaW5nAGNsaWVudFBpY2t1cFNldHRsZVN0YXJ0ZWQAY2xpZW50UGlja3VwU2V0dGxlRGVhZGxpbmUAY2xpZW50UGlja3VwQ29uZmlybWVkU2luY2UAbmV4dENsaWVudFBpY2t1cFNldHRsZUNoZWNrAGNsaWVudFBpY2t1cEV2ZW50VW5pdHMAdmVyaWZ5RXhwZWN0ZWRVbml0cwB2ZXJpZnlSZW1vdGVBdXRob3JpdHkAbG9jYWxDbGllbnRJbnZlbnRvcnkAbGFzdENsaWVudFZpc3VhbFVuaXRzAGxhc3RDbGllbnRWaXN1YWxDcmF0ZVNsb3QAbmV4dENsaWVudFZpc3VhbENoZWNrAGNsaWVudFZpc3VhbFJlZnJlc2hHdWFyZABjbGllbnRWaXN1YWxNb2RlTG9nZ2VkAGNsaWVudFNoZWxmTWlycm9yQXJtZWQAY2xpZW50TWlycm9yVW5pdHMAY2xpZW50TWlycm9yU2hlbGZUb3RhbABuZXh0Q2xpZW50TWlycm9yQ2hlY2sAbmV4dENsaWVudE1pcnJvclJlYXNzZXJ0AGNsaWVudEVtcHR5VmlzdWFsTGF0Y2gAY2xpZW50RW1wdHlWaXN1YWxMYXRjaFVudGlsAG5leHRDbGllbnRFbXB0eVZpc3VhbEVuZm9yY2UAY2xpZW50RW1wdHlWaXN1YWxFbmZvcmNlQ291bnQAY2xpZW50RW1wdHlWaXN1YWxTdGFibGVQYXNzZXMAR2V0Rm9yZWdyb3VuZFdpbmRvdwBHZXRXaW5kb3dUaHJlYWRQcm9jZXNzSWQAT25Jbml0aWFsaXplTWVsb24AT25VcGRhdGUARW5zdXJlUnVudGltZVJlYWR5AEluc3RhbGxJbnZlbnRvcnlIb29rcwBQYXRjaE5hbWVkTWV0aG9kAE1ldGhvZEJhc2UAUGF0Y2hPbmUASW52ZW50b3J5UG9zdGZpeABBcmdJbnQAUHJvY2Vzc0NsaWVudFBpY2t1cFNldHRsZQBDYW5jZWxDbGllbnRQaWNrdXBTZXR0bGUAQ2FuY2VsRm9yTG9jYWxEcm9wAElzTGl2ZUxvY2FsSW52ZW50b3J5AFJlc2V0TG9jYWxUcmFuc2FjdGlvbgBJc0lucHV0T25seUNsaWVudEludmVudG9yeQBSZWNvbmNpbGVDbGllbnRQcmVzZW50YXRpb24AR2V0VG90YWxTaGVsZlByb2R1Y3RzAEFwcGx5Q2xpZW50TWlycm9yQ291bnQAUmVmcmVzaENsaWVudENyYXRlU3RvcmFnZVByZXNlbnRhdGlvbgBSZWZyZXNoQ2xpZW50SW52ZW50b3J5UHJlc2VudGF0aW9uAEFybUNsaWVudEVtcHR5VmlzdWFsTGF0Y2gARW5mb3JjZUNsaWVudEVtcHR5VmlzdWFsTGF0Y2gAR2V0Q3JhdGVVbml0cwBJc1JlbW90ZVN0YXRlQXV0aG9yaXR5AEdldFN0YWJsZUNyYXRlVW5pdHMAUmVhc3NlcnRSZW1vdGVDcmF0ZUNvdW50AEZpbmRGaXJzdE9wZW5TaGVsZgBLaWNrVHJhbnNmZXJJbW1lZGlhdGVseQBUcmFuc2Zlck9uZQBBcHBseUNyYXRlU3RvcmFnZVN5bmMASGFzSW52ZW50b3J5QXV0aG9yaXR5AFN5bmNFbXB0eUNyYXRlSW52ZW50b3J5AEZpbmFsaXplQ3JhdGVTdGF0ZU5hdGl2ZQBWZXJpZnlQZW5kaW5nVHJhbnNmZXIAQ2xlYXJWZXJpZnkARmluZE9iamVjdHNPZlR5cGVBbGwAVHJ5R2V0V29ybGRQb3NpdGlvbgBJc0FjdGl2ZUNvbXBvbmVudABTeXN0ZW0uQ29sbGVjdGlvbnMuR2VuZXJpYwBMaXN0YDEAVG9PYmplY3RMaXN0AENob29zZUVtcHR5Q3JhdGVSZWZyZXNoU2xvdABTYW1lVW5pdHlPYmplY3QARmluZEFycmF5SW50AFNldEFycmF5SW50AEdldEFycmF5T2JqZWN0AFRyeVNldE1lbWJlckludABUcnlTZXRBY3RpdmUAR2V0QXJyYXlJbnQATWVtYmVyAEZpbmRMb2FkZWRUeXBlAEdldE1ldGhvZFdhbGsAR2V0TWV0aG9kQnlOYW1lQW5kQXJnQ291bnQAU2FmZU1ldGhvZHMAVG9JbnQAVG9GbG9hdABUb0Jvb2wATmFtZU9mAEV4Y2VwdGlvbgBGbGF0dGVuAElzR2FtZUZvcmVncm91bmQALmN0b3IAU2hlbGYAU2xvdABTbG90Q2FwYWNpdHkAU2hlbGZOYW1lAGhXbmQAcHJvY2Vzc0lkAFN5c3RlbS5SdW50aW1lLkludGVyb3BTZXJ2aWNlcwBPdXRBdHRyaWJ1dGUAbmFtZQBhcmdjAHBvc3RmaXgAb3JpZ2luYWwAX19pbnN0YW5jZQBfX2FyZ3MAX19vcmlnaW5hbE1ldGhvZABhcmdzAGluZGV4AGZhbGxiYWNrAG5vdwByZWFzb24AYWN0aW9uAGludgBuZXdVbml0cwBjb25zdW1lZABzaGVsZlRvdGFsAHVuaXRzAHVuaXRzMgBleHBlY3RlZFVuaXRzAGV2ZW50VW5pdHMAdW5pdHNCZWZvcmUAdGFyZ2V0AHByb3BlcnR5TmFtZQBjcmF0ZVNsb3QAZGVsYXlNcwB0eXBlAG1heABjb21wb25lbnQAeAB5AHoAdmFsdWUAaWRzAGEAYgBhcnIAd2FudGVkAG9iagBnYW1lT2JqZWN0AGFjdGl2ZQBmdWxsTmFtZQB0AGV4AE1lbG9uSW5mb0F0dHJpYnV0ZQBTeXN0ZW0uUnVudGltZS5Db21waWxlclNlcnZpY2VzAENvbXBpbGF0aW9uUmVsYXhhdGlvbnNBdHRyaWJ1dGUAUnVudGltZUNvbXBhdGliaWxpdHlBdHRyaWJ1dGUAQXV0b1NoZWxmRmlsbGVyAERsbEltcG9ydEF0dHJpYnV0ZQB1c2VyMzIuZGxsAE1lbG9uTG9nZ2VyAE1zZwBnZXRfVXRjTm93AG9wX0xlc3NUaGFuAEFkZABNaW5WYWx1ZQBvcF9JbmVxdWFsaXR5AG9wX1N1YnRyYWN0aW9uAGdldF9Ub3RhbE1pbGxpc2Vjb25kcwBTeXN0ZW0uR2xvYmFsaXphdGlvbgBDdWx0dXJlSW5mbwBnZXRfSW52YXJpYW50Q3VsdHVyZQBJbnQzMgBJRm9ybWF0UHJvdmlkZXIAVG9TdHJpbmcAU3RyaW5nAENvbmNhdABXYXJuaW5nAEFkZE1pbGxpc2Vjb25kcwBUYXJnZXRJbnZvY2F0aW9uRXhjZXB0aW9uAG9wX0VxdWFsaXR5AEJvb2xlYW4AUnVudGltZVR5cGVIYW5kbGUAR2V0VHlwZUZyb21IYW5kbGUARW1wdHlUeXBlcwBBY3RpdmF0b3IAQ3JlYXRlSW5zdGFuY2UAQmluZGluZ0ZsYWdzAEdldE1ldGhvZABNZW1iZXJJbmZvAGdldF9EZWNsYXJpbmdUeXBlAGdldF9OYW1lAFBhcmFtZXRlckluZm8AR2V0UGFyYW1ldGVycwBnZXRfUGFyYW1ldGVyVHlwZQBJc0Fzc2lnbmFibGVGcm9tAFRvTG93ZXJJbnZhcmlhbnQAQ29udGFpbnMASW52b2tlAE1pc3NpbmdNZXRob2RFeGNlcHRpb24AQ29udmVydABUb0ludDMyAG9wX0dyZWF0ZXJUaGFuT3JFcXVhbABNYXRoAFJvdW5kAERvdWJsZQBUb1VwcGVySW52YXJpYW50AE1pbgBnZXRfQ291bnQATWF4AGdldF9JdGVtAEdldE1ldGhvZHMAZ2V0X0lzR2VuZXJpY01ldGhvZERlZmluaXRpb24ATWFrZUdlbmVyaWNNZXRob2QAU3lzdGVtLkNvbGxlY3Rpb25zAElFbnVtZXJhYmxlAElFbnVtZXJhdG9yAEdldEVudW1lcmF0b3IAZ2V0X0N1cnJlbnQATW92ZU5leHQASURpc3Bvc2FibGUARGlzcG9zZQBUb0FycmF5AGdldF9GdWxsTmFtZQBSZWZlcmVuY2VFcXVhbHMARXF1YWxzAEdldFR5cGUAQmluZGVyAFBhcmFtZXRlck1vZGlmaWVyAElMaXN0AHNldF9JdGVtAFByb3BlcnR5SW5mbwBHZXRQcm9wZXJ0eQBnZXRfQ2FuV3JpdGUAR2V0SW5kZXhQYXJhbWV0ZXJzAENoYW5nZVR5cGUAZ2V0X1Byb3BlcnR5VHlwZQBTZXRWYWx1ZQBHZXRWYWx1ZQBJc051bGxPckVtcHR5AEZpZWxkSW5mbwBHZXRGaWVsZABnZXRfRmllbGRUeXBlAGdldF9CYXNlVHlwZQBBcHBEb21haW4AZ2V0X0N1cnJlbnREb21haW4AQXNzZW1ibHkAR2V0QXNzZW1ibGllcwBUb1NpbmdsZQBUb0Jvb2xlYW4AZ2V0X0lubmVyRXhjZXB0aW9uAGdldF9NZXNzYWdlAEludFB0cgBaZXJvAFN5c3RlbS5EaWFnbm9zdGljcwBQcm9jZXNzAEdldEN1cnJlbnRQcm9jZXNzAGdldF9JZAAuY2N0b3IARnJvbU1pbGxpc2Vjb25kcwAAAGFbAEEAdQB0AG8AIABTAGgAZQBsAGYAIABGAGkAbABsAGUAcgAgAHYAMAAuADQALgA0AF0AIABMAG8AYQBkAGUAZAAgAGIAeQAgAGMAaABhAGQAaQA3AGIAYQByAGsALgAAgOdbAEEAdQB0AG8AIABTAGgAZQBsAGYAIABGAGkAbABsAGUAcgAgAHYAMAAuADQALgA0AF0AIABFAFYARQBOAFQALQBUAFIASQBHAEcARQBSACAAdABlAHMAdAA6ACAAcABpAGMAawBpAG4AZwAgAHUAcAAgAGEAIABwAHIAbwBkAHUAYwB0ACAAYwByAGEAdABlACAAYQByAG0AcwAgAGEAdQB0AG8AbQBhAHQAaQBjACAAcwBoAGUAbABmACAAZgBpAGwAbABpAG4AZwAgAGkAbQBtAGUAZABpAGEAdABlAGwAeQAuAAGAqVsAQQB1AHQAbwAgAFMAaABlAGwAZgAgAEYAaQBsAGwAZQByACAAdgAwAC4ANAAuADQAXQAgAE4AbwAgAHMAaABlAGwAZgAgAGkAbgB0AGUAcgBhAGMAdABpAG8AbgAgAGEAbgBkACAAbgBvACAAcwB0AG8AYwBrAGkAbgBnACAAcwBjAHIAZQBlAG4AIABhAHIAZQAgAHIAZQBxAHUAaQByAGUAZAAuAACBOVsAQQB1AHQAbwAgAFMAaABlAGwAZgAgAEYAaQBsAGwAZQByACAAdgAwAC4ANAAuADQAXQAgAEMAYQByAHQAbwBuACAAcABpAGMAawB1AHAAIABpAHMAIABkAGUAdABlAGMAdABlAGQAIABmAHIAbwBtACAAbgBhAHQAaQB2AGUAIABJAG4AdgBlAG4AdABvAHIAeQBNAGEAbgBhAGcAZQByAC4AUABpAGMAawB1AHAATgBlAHcATwBiAGoAKAAwACwAIABhAG0AbwB1AG4AdAAsACAAYQBtAG8AdQBuAHQAMgApACwAIABuAG8AdAAgAGIAeQAgAHAAbwBsAGwAaQBuAGcAIABmAG8AcgAgAHQAaABlACAAcABsAGEAeQBlAHIAIABpAG4AdgBlAG4AdABvAHIAeQAuAACBZVsAQQB1AHQAbwAgAFMAaABlAGwAZgAgAEYAaQBsAGwAZQByACAAdgAwAC4ANAAuADQAXQAgAEEAbgB5ACAAaQBuAGMAbwBtAHAAbABlAHQAZQAgAHMAaABlAGwAZgAgAG0AYQB5ACAAYgBlACAAZgBpAGwAbABlAGQALgAgAE4AbwAgAGQAaQBzAHQAYQBuAGMAZQAvAG4AZQBhAHIAZQBzAHQALQBzAGgAZQBsAGYAIABjAGEAbABjAHUAbABhAHQAaQBvAG4AIABpAHMAIAB1AHMAZQBkAC4AIABFAGEAYwBoACAAcwBoAGUAbABmACAAYQBkAGQAIABhAG4AZAAgAGMAcgBhAHQAZQAgAGQAZQBjAHIAZQBtAGUAbgB0ACAAaQBzACAAdgBlAHIAaQBmAGkAZQBkACAAYgBlAGYAbwByAGUAIAB0AGgAZQAgAG4AZQB4AHQAIAB1AG4AaQB0AC4AAYEhWwBBAHUAdABvACAAUwBoAGUAbABmACAARgBpAGwAbABlAHIAIAB2ADAALgA0AC4ANABdACAAdgAwAC4ANAAuADQAIABMAE8AQwBBAEwALQBQAEwAQQBZAEUAUgAgAE0ATwBEAEUAOgAgAG8AbgBsAHkAIAB0AGgAZQAgAHAAZQByAHMAbwBuACAAcgB1AG4AbgBpAG4AZwAgAHQAaABpAHMAIABtAG8AZAAgAGMAYQBuACAAdAByAGkAZwBnAGUAcgAgAGEAdQB0AG8AIABzAGgAZQBsAGYAIABmAGkAbABsAGkAbgBnACAAYgB5ACAAaABvAGwAZABpAG4AZwAgAGEAIABwAHIAbwBkAHUAYwB0ACAAYwByAGEAdABlAC4AAYEPWwBBAHUAdABvACAAUwBoAGUAbABmACAARgBpAGwAbABlAHIAIAB2ADAALgA0AC4ANABdACAAVwBvAHIAawBzACAAdABoAGUAIABzAGEAbQBlACAAdwBoAGUAdABoAGUAcgAgAHQAaABpAHMAIABtAG8AZAAgAG8AdwBuAGUAcgAgAGkAcwAgAHQAaABlACAASABPAFMAVAAgAG8AcgAgAGEAIABDAEwASQBFAE4AVAAuACAATgBvACAAYwBvAHAAeQAgAGkAcwAgAHIAZQBxAHUAaQByAGUAZAAgAG8AbgAgAHQAaABlACAAbwB0AGgAZQByACAAcABsAGEAeQBlAHIAJwBzACAAUABDAC4AAYGrWwBBAHUAdABvACAAUwBoAGUAbABmACAARgBpAGwAbABlAHIAIAB2ADAALgA0AC4ANABdACAASABPAFMAVAAgAGwAbwBjAGEAbAAgAHAAbABhAHkAZQByADoAIAB1AHMAZQBzACAAdABoAGUAIABlAHgAaQBzAHQAaQBuAGcAIABzAHQAYQB0AGUALQBhAHUAdABoAG8AcgBpAHQAeQAgAHMAaABlAGwAZgAvAGkAbgB2AGUAbgB0AG8AcgB5ACAAcABhAHQAaAAuACAAQwBMAEkARQBOAFQAIABsAG8AYwBhAGwAIABwAGwAYQB5AGUAcgA6ACAAcwBlAG4AZABzACAAdABoAGUAIABuAGEAdABpAHYAZQAgAHMAaABlAGwAZgAvAGkAdABlAG0AIABSAFAAQwAgAGMAbwBtAG0AYQBuAGQAcwAgAHQAbwAgAHQAaABlACAAaABvAHMAdAAgAHcAaABpAGwAZQAgAHUAcABkAGEAdABpAG4AZwAgAGkAdABzACAAbwB3AG4AIABjAHIAYQB0AGUAIABsAG8AYwBhAGwAbAB5AC4AAYErWwBBAHUAdABvACAAUwBoAGUAbABmACAARgBpAGwAbABlAHIAIAB2ADAALgA0AC4ANABdACAAUgBlAG0AbwB0AGUAIABwAGwAYQB5AGUAcgBzACAAdwBoAG8AIABkAG8AIABuAG8AdAAgAGgAYQB2AGUAIAB0AGgAZQAgAG0AbwBkACAAYQByAGUAIABpAGcAbgBvAHIAZQBkACAAZQB2AGUAbgAgAHcAaABlAG4AIAB0AGgAaQBzACAAUABDACAAaQBzACAAdABoAGUAIABoAG8AcwB0ADsAIAB0AGgAZQBpAHIAIABjAHIAYQB0AGUAIABwAGkAYwBrAHUAcABzACAAYwBhAG4AbgBvAHQAIABhAHIAbQAgAHQAaABpAHMAIABtAG8AZAAuAACBb1sAQQB1AHQAbwAgAFMAaABlAGwAZgAgAEYAaQBsAGwAZQByACAAdgAwAC4ANAAuADQAXQAgAHYAMAAuADQALgA0ACAASgBPAEkATgAtAFMAQQBGAEUAOgAgAG8AbgBsAHkAIABsAG8AYwBhAGwAIABwAGkAYwBrAHUAcAAvAGQAcgBvAHAALwB0AGgAcgBvAHcAIABhAGMAdABpAG8AbgAgAG0AZQB0AGgAbwBkAHMAIABhAHIAZQAgAEgAYQByAG0AbwBuAHkALQBwAGEAdABjAGgAZQBkADsAIABoAG8AbABkAGkAbgBnAC0AaQBuAGQAZQB4ACAAUgBQAEMALwBsAG8AYwBhAGwAIABtAGUAdABoAG8AZABzACAAcgBlAG0AYQBpAG4AIAB1AG4AcABhAHQAYwBoAGUAZAAgAGQAdQByAGkAbgBnACAAbQB1AGwAdABpAHAAbABhAHkAZQByACAAagBvAGkAbgAuAAGBZVsAQQB1AHQAbwAgAFMAaABlAGwAZgAgAEYAaQBsAGwAZQByACAAdgAwAC4ANAAuADQAXQAgAHYAMAAuADQALgA0ACAAUwBFAFMAUwBJAE8ATgAgAFIARQBTAEUAVAA6ACAAcwB3AGkAdABjAGgAaQBuAGcAIABoAG8AcwB0AC8AYwBsAGkAZQBuAHQAIABsAG8AYgBiAGkAZQBzACAAZABpAHMAYwBhAHIAZABzACAAcwB0AGEAbABlACAAYwByAGEAdABlAC8AaQBuAHYAZQBuAHQAbwByAHkAIAB0AHIAYQBuAHMAYQBjAHQAaQBvAG4AIABzAHQAYQB0AGUAIABiAGUAZgBvAHIAZQAgAGEAbgB5ACAAUgBQAEMAIABjAGEAbgAgAHIAdQBuACAAbwBuACAAYQBuACAAbwBsAGQAIABGAHUAcwBpAG8AbgAgAGIAZQBoAGEAdgBpAG8AdQByAC4AAIJzWwBBAHUAdABvACAAUwBoAGUAbABmACAARgBpAGwAbABlAHIAIAB2ADAALgA0AC4ANABdACAAdgAwAC4ANAAuADQAIABDAEwASQBFAE4AVAAgAFAASQBDAEsAVQBQACAAUwBFAFQAVABMAEUAOgAgAHcAaABlAG4AIABUAEgASQBTACAAbQBvAGQAIABvAHcAbgBlAHIAIABpAHMAIABhACAAYwBsAGkAZQBuAHQALAAgAEEAdQB0AG8AIABTAGgAZQBsAGYAIABGAGkAbABsAGUAcgAgAHcAYQBpAHQAcwAgAGYAbwByACAAdABoAGUAIABjAHIAYQB0AGUAIAB0AG8AIABiAGUAIABwAHIAZQBzAGUAbgB0AC8AaABlAGwAZAAgAGkAbgAgAGwAbwBjAGEAbAAgAGkAbgB2AGUAbgB0AG8AcgB5ACAAZgBvAHIAIAAyADUAMAAgAG0AcwAgAGIAZQBmAG8AcgBlACAAcwBlAG4AZABpAG4AZwAgAGEAbgB5ACAAcwBoAGUAbABmACAAbwByACAAcwB0AG8AcgBhAGcAZQAgAFIAUABDAC4AIABNAGEAeABpAG0AdQBtACAAdwBhAGkAdAAgAGkAcwAgADEALgA1ACAAcwBlAGMAbwBuAGQAcwA7ACAAZgBhAGkAbABlAGQAIABwAGkAYwBrAHUAcAAgAGMAbwBuAGYAaQByAG0AYQB0AGkAbwBuACAAaQBzACAAYwBhAG4AYwBlAGwAbABlAGQAIAB3AGkAdABoAG8AdQB0ACAAdABvAHUAYwBoAGkAbgBnACAAaQBuAHYAZQBuAHQAbwByAHkALgAAgXNbAEEAdQB0AG8AIABTAGgAZQBsAGYAIABGAGkAbABsAGUAcgAgAHYAMAAuADQALgA0AF0AIAB2ADAALgA0AC4ANAAgAEQAUgBPAFAAIABTAFQATwBQADoAIABsAG8AYwBhAGwAIABEAHIAbwBwAE8AYgBqAGUAYwB0AC8AVABoAHIAbwB3AE8AYgBqAGUAYwB0ACAAYwBhAG4AYwBlAGwAcwAgAEEAdQB0AG8AIABTAGgAZQBsAGYAIABGAGkAbABsAGUAcgAgAGkAbQBtAGUAZABpAGEAdABlAGwAeQAsACAAcwBvACAAbgBvACAAYwBvAG4AdABpAG4AdQBlAGQAIABwAG8AcwB0AC0AZAByAG8AcAAgAHMAdABvAGMAawBpAG4AZwAgAGwAbwBvAHAAIABjAGEAbgAgAHIAdQBuACAAdwBoAGkAbABlACAARgB1AHMAaQBvAG4AIABjAGEAdABjAGgAZQBzACAAdQBwAC4AAYGHWwBBAHUAdABvACAAUwBoAGUAbABmACAARgBpAGwAbABlAHIAIAB2ADAALgA0AC4ANABdACAAdgAwAC4ANAAuADQAIABOAE8ALQBTAFAAQQBNACAARQBNAFAAVABZACAASABBAE4ARAA6ACAAdABoAGUAIABvAGwAZAAgADIALgA1AC0AcwBlAGMAbwBuAGQAIAAvACAANwAwAC0AbQBzACAAZgBvAHIAYwBlAGQAIABlAG0AcAB0AHkALQBoAGEAbgBkACAAbABvAG8AcAAgAGkAcwAgAHIAZQBwAGwAYQBjAGUAZAAgAGIAeQAgAGEAIABzAGgAbwByAHQAIABzAHQAYQBiAGkAbABpAHQAeQAgAGMAaABlAGMAawAgAHQAaABhAHQAIABzAHQAbwBwAHMAIABhAHMAIABzAG8AbwBuACAAYQBzACAAZQBtAHAAdAB5AC0AaABhAG4AZAAgAHMAdABhAHQAZQAgAGkAcwAgAGMAbwBuAGYAaQByAG0AZQBkAC4AAYFtWwBBAHUAdABvACAAUwBoAGUAbABmACAARgBpAGwAbABlAHIAIAB2ADAALgA0AC4ANABdACAAQQB0ACAAegBlAHIAbwAsACAAdABoAGUAIABtAG8AZAAgAGMAbABlAGEAcgBzACAAdABoAGUAIABMAE8AQwBBAEwAIABvAHcAbgBlAHIAJwBzACAAYwByAGEAdABlACAAcwBsAG8AdAAgAGEAbgBkACAAawBlAGUAcABzACAAdABoAGUAIABsAG8AYwBhAGwAIABlAG0AcAB0AHkALQBoAGEAbgBkACAAdgBpAHMAdQBhAGwAIABzAHUAcABwAHIAZQBzAHMAZQBkACAAYgByAGkAZQBmAGwAeQAgAHMAbwAgAHQAaABlACAAZQBtAHAAdAB5ACAAYgBvAHgAIABjAGEAbgBuAG8AdAAgAHIAZQBtAGEAaQBuACAAcwB0AHUAYwBrACAAaQBuACAAaABhAG4AZAAuAAGAi28AbABkACAAbABvAGMAYQBsACAASQBuAHYAZQBuAHQAbwByAHkATQBhAG4AYQBnAGUAcgAgAHcAYQBzACAAZABlAHQAYQBjAGgAZQBkACAAZAB1AHIAaQBuAGcAIABhACAAbABvAGIAYgB5AC8AcwBlAHMAcwBpAG8AbgAgAGMAaABhAG4AZwBlAABvcABlAG4AZABpAG4AZwAgAHQAcgBhAG4AcwBmAGUAcgAgAGIAZQBsAG8AbgBnAGUAZAAgAHQAbwAgAHQAaABlACAAcAByAGUAdgBpAG8AdQBzACAAbABvAGIAYgB5AC8AcwBlAHMAcwBpAG8AbgAAGWgAbwBsAGQAaQBuAGcASQBuAGQAZQB4AACA4VsAQQB1AHQAbwAgAFMAaABlAGwAZgAgAEYAaQBsAGwAZQByACAAdgAwAC4ANAAuADQAXQAgAFIAZQBtAG8AdABlACAAYwByAGEAdABlACAAbwB3AG4AZQByACAAcgBlAG0AYQBpAG4AZQBkACAAbwBmAGYAIAB0AGgAZQAgAGMAcgBhAHQAZQAgAHMAbABvAHQAIABmAG8AcgAgADkAMAAwACAAbQBzADsAIABhAHUAdABvAG0AYQB0AGkAYwAgAHMAdABvAGMAawBpAG4AZwAgAHAAYQB1AHMAZQBkAC4AAICXWwBBAHUAdABvACAAUwBoAGUAbABmACAARgBpAGwAbABlAHIAIAB2ADAALgA0AC4ANABdACAASABlAGwAZAAgAGMAcgBhAHQAZQAgAGkAcwAgAGUAbQBwAHQAeQA7ACAAYQB1AHQAbwBtAGEAdABpAGMAIABzAHQAbwBjAGsAaQBuAGcAIABzAHQAbwBwAHAAZQBkAC4AAHFbAEEAdQB0AG8AIABTAGgAZQBsAGYAIABGAGkAbABsAGUAcgAgAHYAMAAuADQALgA0AF0AIABIAE8ATABEAEkATgBHACAAQwBSAEEAVABFACAAYwBvAG4AZgBpAHIAbQBlAGQAIAB3AGkAdABoACAAAFkgAHUAbgBpAHQAKABzACkALgAgAFMAZQBhAHIAYwBoAGkAbgBnACAAZgBvAHIAIABtAGkAcwBzAGkAbgBnACAAcwBoAGUAbABmACAAcwB0AG8AYwBrAC4AAH9bAEEAdQB0AG8AIABTAGgAZQBsAGYAIABGAGkAbABsAGUAcgAgAHYAMAAuADQALgA0AF0AIABOAG8AIABpAG4AYwBvAG0AcABsAGUAdABlACAAcwBoAGUAbABmACAAZgBvAHUAbgBkACAAcgBpAGcAaAB0ACAAbgBvAHcALgAAX1sAQQB1AHQAbwAgAFMAaABlAGwAZgAgAEYAaQBsAGwAZQByACAAdgAwAC4ANAAuADQAXQAgAE4AYQB0AGkAdgBlACAAYwBhAGwAbAAgAGYAYQBpAGwAZQBkADoAIAAAcVsAQQB1AHQAbwAgAFMAaABlAGwAZgAgAEYAaQBsAGwAZQByACAAdgAwAC4ANAAuADQAXQAgAEEAdQB0AG8AbQBhAHQAaQBjACAAcwB0AG8AYwBrACAAcABhAHMAcwAgAGYAYQBpAGwAZQBkADoAIAAAK1UAbgBpAHQAeQBFAG4AZwBpAG4AZQAuAFIAZQBzAG8AdQByAGMAZQBzAAAvSQBsADIAQwBwAHAALgBJAG4AdgBlAG4AdABvAHIAeQBNAGEAbgBhAGcAZQByAAAnSQBsADIAQwBwAHAALgBSAGUAcwB0AG8AYwBrAFMAaABlAGwAZgAAJ0kAbAAyAEMAcABwAC4AUwBoAGUAbABmAE0AYQBuAGEAZwBlAHIAAC9JAGwAMgBDAHAAcAAuAFMAaABlAGwAZgBJAHQAZQBtAE0AYQBuAGEAZwBlAHIAACVIAGEAcgBtAG8AbgB5AEwAaQBiAC4ASABhAHIAbQBvAG4AeQAAMUgAYQByAG0AbwBuAHkATABpAGIALgBIAGEAcgBtAG8AbgB5AE0AZQB0AGgAbwBkAAAfUgBwAGMAXwBDAE0ARABfAEEAZABkAEkAdABlAG0AADdSAHAAYwBfAEMATQBEAF8AUgBlAGMAYQBsAGMAdQBsAGEAdABlAFAAcgBvAGQAdQBjAHQAcwAAL0MAaABhAG4AZwBlAFAAbABhAHkAZQByAEkAdABlAG0AUwB0AG8AcgBhAGcAZQAAM1IAcABjAF8AQwBNAEQAXwBDAGgAYQBuAGcAZQBJAHQAZQBtAFMAdABvAHIAYQBnAGUAACtSAHAAYwBfAEMAaABhAG4AZwBlAEkAdABlAG0AUwB0AG8AcgBhAGcAZQAAM1IAcABjAF8AVQBwAGQAYQB0AGUASQBuAHYAZQBuAHQAbwByAHkARgBvAHIAQQBsAGwAAD1SAHAAYwBfAEMATQBEAF8AVQBwAGQAYQB0AGUASQBuAHYAZQBuAHQAbwByAHkARgBvAHIASABvAHMAdAAALVUAcABkAGEAdABlAEkAbgB2AGUAbgB0AG8AcgB5AFMAbABvAHQAcwBVAEkAACFVAG4AcABhAHUAcwBlAEkAbgB2AGUAbgB0AG8AcgB5AAAlVQBwAGQAYQB0AGUASABvAGwAZABpAG4AZwBJAG4AZABlAHgAADVSAHAAYwBfAEMATQBEAF8AVQBwAGQAYQB0AGUASABvAGwAZABpAG4AZwBJAG4AZABlAHgAAC1SAHAAYwBfAFUAcABkAGEAdABlAEgAbwBsAGQAaQBuAGcASQBuAGQAZQB4AAAtVQBwAGQAYQB0AGUAQwB1AHIASQBuAHYAZQBuAHQAbwByAHkAUwBsAG8AdAAAPVIAcABjAF8AQwBNAEQAXwBVAHAAZABhAHQAZQBDAHUAcgBJAG4AdgBlAG4AdABvAHIAeQBTAGwAbwB0AAA1UgBwAGMAXwBVAHAAZABhAHQAZQBDAHUAcgBJAG4AdgBlAG4AdABvAHIAeQBTAGwAbwB0AACA2VsAQQB1AHQAbwAgAFMAaABlAGwAZgAgAEYAaQBsAGwAZQByACAAdgAwAC4ANAAuADQAXQAgAFIAdQBuAHQAaQBtAGUAIAByAGUAYQBkAHkALgAgAE4AYQB0AGkAdgBlACAAcwBoAGUAbABmACAAbQBlAHQAaABvAGQAcwAgAHIAZQBzAG8AbAB2AGUAZAAgAGEAbgBkACAAaQBuAHYAZQBuAHQAbwByAHkAIABlAHYAZQBuAHQAIABoAG8AbwBrAHMAIABpAG4AcwB0AGEAbABsAGUAZAAuAABfYwBoAGEAZABpADcAYgBhAHIAawAuAHMAaABpAGYAdABhAHQAbQBpAGQAbgBpAGcAaAB0AC4AYQB1AHQAbwBzAGgAZQBsAGYAZgBpAGwAbABlAHIALgB2ADAANAAwAAAhSQBuAHYAZQBuAHQAbwByAHkAUABvAHMAdABmAGkAeAAAGVAAaQBjAGsAdQBwAE4AZQB3AE8AYgBqAAAVRAByAG8AcABPAGIAagBlAGMAdAAAF1QAaAByAG8AdwBPAGIAagBlAGMAdAAAS1sAQQB1AHQAbwAgAFMAaABlAGwAZgAgAEYAaQBsAGwAZQByACAAdgAwAC4ANAAuADQAXQAgAEkAbgBzAHQAYQBsAGwAZQBkACAAAEEgAG4AYQB0AGkAdgBlACAAaQBuAHYAZQBuAHQAbwByAHkAIABlAHYAZQBuAHQAIABoAG8AbwBrACgAcwApAC4AAICPWwBBAHUAdABvACAAUwBoAGUAbABmACAARgBpAGwAbABlAHIAIAB2ADAALgA0AC4ANABdACAATgBvACAAaQBuAHYAZQBuAHQAbwByAHkAIABlAHYAZQBuAHQAIABoAG8AbwBrAHMAIABjAG8AdQBsAGQAIABiAGUAIABpAG4AcwB0AGEAbABsAGUAZAAuAABxWwBBAHUAdABvACAAUwBoAGUAbABmACAARgBpAGwAbABlAHIAIAB2ADAALgA0AC4ANABdACAASQBuAHYAZQBuAHQAbwByAHkAIABoAG8AbwBrACAAcwBlAHQAdQBwACAAZgBhAGkAbABlAGQAOgAgAABZWwBBAHUAdABvACAAUwBoAGUAbABmACAARgBpAGwAbABlAHIAIAB2ADAALgA0AC4ANABdACAAUABhAHQAYwBoACAAZgBhAGkAbABlAGQAIABmAG8AcgAgAAAFOgAgAAALUABhAHQAYwBoAAABAA9wAG8AcwB0AGYAaQB4AABBSABhAHIAbQBvAG4AeQAuAFAAYQB0AGMAaAAgAG8AdgBlAHIAbABvAGEAZAAgAG4AbwB0ACAAZgBvAHUAbgBkAAAjSABhAHMAUwB0AGEAdABlAEEAdQB0AGgAbwByAGkAdAB5AAAjSABhAHMASQBuAHAAdQB0AEEAdQB0AGgAbwByAGkAdAB5AAANQwBMAEkARQBOAFQAAAlIAE8AUwBUAABvWwBBAHUAdABvACAAUwBoAGUAbABmACAARgBpAGwAbABlAHIAIAB2ADAALgA0AC4ANABdACAATABPAEMAQQBMACAAQwBBAFIAVABPAE4AIABQAEkAQwBLAFUAUAAgAC0APgAgAHIAbwBsAGUAPQABESAAYQBtAG8AdQBuAHQAPQAAFSAAcwB0AG8AcgBhAGcAZQAyAD0AAFkuACAAQQB1AHQAbwAtAGYAaQBsAGwAIABhAHIAbQBlAGQAIABvAG4AIABUAEgASQBTACAAbQBvAGQAIABvAHcAbgBlAHIAJwBzACAAYwByAGEAdABlAC4AAYGpWwBBAHUAdABvACAAUwBoAGUAbABmACAARgBpAGwAbABlAHIAIAB2ADAALgA0AC4ANABdACAAQwBMAEkARQBOAFQAIABQAEkAQwBLAFUAUAAgAFMARQBUAFQATABFACAAQQBSAE0ARQBEACAALQA+ACAAdwBhAGkAdABpAG4AZwAgAGYAbwByACAAYwByAGEAdABlACAASQBEACAAMAAgACsAIABwAG8AcwBpAHQAaQB2AGUAIABzAHQAbwByAGEAZwBlACAAKwAgAGgAbwBsAGQAaQBuAGcASQBuAGQAZQB4ACAAMAAgAHQAbwAgAHIAZQBtAGEAaQBuACAAYwBvAG4AZgBpAHIAbQBlAGQAIABmAG8AcgAgADIANQAwACAAbQBzAC4AIABOAG8AIABzAGgAZQBsAGYALwBzAHQAbwByAGEAZwBlACAAUgBQAEMAcwAgAHcAaQBsAGwAIAByAHUAbgAgAGQAdQByAGkAbgBnACAAdABoAGkAcwAgAHcAaQBuAGQAbwB3ACAAKABtAGEAeAAgADEANQAwADAAIABtAHMAKQAuAAFxWwBBAHUAdABvACAAUwBoAGUAbABmACAARgBpAGwAbABlAHIAIAB2ADAALgA0AC4ANABdACAAUgBFAE0ATwBUAEUAIABIAE8ATABEAEkATgBHACAAdAByAGEAbgBzAGkAZQBuAHQAIABpAGQAeAA9AABtOwAgAGcAcgBhAGMAZQAgAHAAZQByAGkAbwBkACAAcwB0AGEAcgB0AGUAZAAgAGkAbgBzAHQAZQBhAGQAIABvAGYAIABwAGEAdQBzAGkAbgBnACAAaQBtAG0AZQBkAGkAYQB0AGUAbAB5AC4AAICpWwBBAHUAdABvACAAUwBoAGUAbABmACAARgBpAGwAbABlAHIAIAB2ADAALgA0AC4ANABdACAAQwByAGEAdABlACAAbgBvACAAbABvAG4AZwBlAHIAIABzAGUAbABlAGMAdABlAGQALwBoAGUAbABkADsAIABhAHUAdABvAG0AYQB0AGkAYwAgAHMAdABvAGMAawBpAG4AZwAgAHAAYQB1AHMAZQBkAC4AAHNsAG8AYwBhAGwAIABJAG4AdgBlAG4AdABvAHIAeQBNAGEAbgBhAGcAZQByACAAYwBoAGEAbgBnAGUAZAAgAGIAZQBmAG8AcgBlACAAcABpAGMAawB1AHAAIABjAG8AbgBmAGkAcgBtAGEAdABpAG8AbgAAGWkAbgB2AGUAbgB0AG8AcgB5AEkAZABzAACAwVsAQQB1AHQAbwAgAFMAaABlAGwAZgAgAEYAaQBsAGwAZQByACAAdgAwAC4ANAAuADQAXQAgAEMATABJAEUATgBUACAAUABJAEMASwBVAFAAIABDAE8ATgBGAEkAUgBNAEUARAAgAC0APgAgAGMAcgBhAHQAZQAgAGkAcwAgAHAAcgBlAHMAZQBuAHQAIABpAG4AIABsAG8AYwBhAGwAIABpAG4AdgBlAG4AdABvAHIAeQAgACgAcwBsAG8AdAA9AAERLAAgAHUAbgBpAHQAcwA9AACAgykALgAgAEgAbwBsAGQAaQBuAGcAIABmAG8AcgAgAGEAIAAyADUAMAAgAG0AcwAgAHMAdABhAGIAaQBsAGkAdAB5ACAAdwBpAG4AZABvAHcAIABiAGUAZgBvAHIAZQAgAGEAdQB0AG8ALQBmAGkAbABsACAAcwB0AGEAcgB0AHMALgABgQtbAEEAdQB0AG8AIABTAGgAZQBsAGYAIABGAGkAbABsAGUAcgAgAHYAMAAuADQALgA0AF0AIABDAEwASQBFAE4AVAAgAFAASQBDAEsAVQBQACAAUwBFAFQAVABMAEUARAAgAC0APgAgAHYAYQBuAGkAbABsAGEAIABwAGkAYwBrAHUAcAAgAHMAdABhAHkAZQBkACAAcgBlAGcAaQBzAHQAZQByAGUAZAAgAGYAbwByACAAMgA1ADAAIABtAHMAOwAgAGEAdQB0AG8ALQBmAGkAbABsACAAbQBhAHkAIABzAHQAYQByAHQAIABuAG8AdwAuACAAVABvAHQAYQBsACAAdwBhAGkAdAA9AAEXIABtAHMALAAgAHUAbgBpAHQAcwA9AAADLgAAgKtjAHIAYQB0AGUAIABuAGUAdgBlAHIAIAByAGUAbQBhAGkAbgBlAGQAIAByAGUAZwBpAHMAdABlAHIAZQBkAC8AaABlAGwAZAAgAGYAbwByACAAdABoAGUAIAByAGUAcQB1AGkAcgBlAGQAIABzAHQAYQBiAGkAbABpAHQAeQAgAHcAaQBuAGQAbwB3ACAAdwBpAHQAaABpAG4AIAAxADUAMAAwACAAbQBzAAB7WwBBAHUAdABvACAAUwBoAGUAbABmACAARgBpAGwAbABlAHIAIAB2ADAALgA0AC4ANABdACAAQwBMAEkARQBOAFQAIABQAEkAQwBLAFUAUAAgAFMARQBUAFQATABFACAAQwBBAE4AQwBFAEwATABFAEQAIAAtAD4AIAABgIMuACAAQQB1AHQAbwAgAFMAaABlAGwAZgAgAEYAaQBsAGwAZQByACAAbQBhAGQAZQAgAG4AbwAgAHMAaABlAGwAZgAvAHMAdABvAHIAYQBnAGUAIABjAGgAYQBuAGcAZQAgAGYAbwByACAAdABoAGkAcwAgAHAAaQBjAGsAdQBwAC4AAENbAEEAdQB0AG8AIABTAGgAZQBsAGYAIABGAGkAbABsAGUAcgAgAHYAMAAuADQALgA0AF0AIABMAE8AQwBBAEwAIAAAgNMgAC0APgAgAEEAdQB0AG8AIABTAGgAZQBsAGYAIABGAGkAbABsAGUAcgAgAGMAYQBuAGMAZQBsAGwAZQBkACAAaQBtAG0AZQBkAGkAYQB0AGUAbAB5AC4AIABOAG8AIABmAHUAcgB0AGgAZQByACAAcwBoAGUAbABmAC8AcwB0AG8AcgBhAGcAZQAgAFIAUABDACAAdwBpAGwAbAAgAGIAZQAgAHMAdABhAHIAdABlAGQAIABmAG8AcgAgAHQAaABhAHQAIABjAHIAYQB0AGUALgABDU8AYgBqAGUAYwB0AAAbTgBlAHQAdwBvAHIAawBPAGIAagBlAGMAdAAAJVMAdABhAHQAZQBCAHUAZgBmAGUAcgBJAHMAVgBhAGwAaQBkAABZWwBBAHUAdABvACAAUwBoAGUAbABmACAARgBpAGwAbABlAHIAIAB2ADAALgA0AC4ANABdACAAUwBFAFMAUwBJAE8ATgAgAFIARQBTAEUAVAAgAC0APgAgAAFTLgAgAFcAYQBpAHQAaQBuAGcAIABmAG8AcgAgAGEAIABmAHIAZQBzAGgAIABMAE8AQwBBAEwAIABjAHIAYQB0AGUAIABwAGkAYwBrAHUAcAAuAACAxVsAQQB1AHQAbwAgAFMAaABlAGwAZgAgAEYAaQBsAGwAZQByACAAdgAwAC4ANAAuADQAXQAgAEMATABJAEUATgBUACAATQBJAFIAUgBPAFIAIABQAEEAVQBTAEUARAAgAC0APgAgAGMAcgBhAHQAZQAgAGkAcwAgAG4AbwAgAGwAbwBuAGcAZQByACAAdABoAGUAIABoAGUAbABkACAAaQB0AGUAbQAgACgAaABvAGwAZABpAG4AZwBJAG4AZABlAHgAPQABBSkALgAAGWkAdABlAG0AUwB0AG8AcgBhAGcAZQBzAAAbaQB0AGUAbQBTAHQAbwByAGEAZwBlAHMAMgAARW0AaQByAHIAbwByACAAbwBiAHMAZQByAHYAZQBkACAAYwBsAGUAYQByAGUAZAAgAGMAcgBhAHQAZQAgAHMAbABvAHQAAICDWwBBAHUAdABvACAAUwBoAGUAbABmACAARgBpAGwAbABlAHIAIAB2ADAALgA0AC4ANABdACAAQwBsAGkAZQBuAHQAIABzAGgAZQBsAGYALQBtAGkAcgByAG8AcgAgAHIAZQBjAG8AbgBjAGkAbABlACAAZgBhAGkAbABlAGQAOgAgAAEfcAByAG8AZAB1AGMAdABzAE8AbgBTAGgAZQBsAGYAAHdbAEEAdQB0AG8AIABTAGgAZQBsAGYAIABGAGkAbABsAGUAcgAgAHYAMAAuADQALgA0AF0AIABDAEwASQBFAE4AVAAgAE0ASQBSAFIATwBSACAAQwBPAFUATgBUACAALQA+ACAAcwBoAGUAbAB2AGUAcwAgACsAARMgAHwAIABjAHIAYQB0AGUAIAAABS0APgABHSAAfAAgAHMAaABlAGwAZgBUAG8AdABhAGwAPQAAIWkAbgB2AGUAbgB0AG8AcgB5AEEAbQBvAHUAbgB0AHMAAAt0AHIAYQBzAGgAACFjAHUAcgBJAG4AdgBlAG4AdABvAHIAeQBTAGwAbwB0AAAXaABvAGwAZABpAG4AZwBPAGIAagBzAAA1YwBsAGkAZQBuAHQAIABtAGkAcgByAG8AcgAgAHIAZQBhAGMAaABlAGQAIAB6AGUAcgBvAACAg1sAQQB1AHQAbwAgAFMAaABlAGwAZgAgAEYAaQBsAGwAZQByACAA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cwBhAGYAZQB0AHkAIAB3AGkAbgBkAG8AdwAgAGUAbgBkAGUAZAAgAGEAZgB0AGUAcgAgAAErIABjAG8AcgByAGUAYwB0AGkAdgBlACAAcABhAHMAcwAoAGUAcwApAC4AABVhAGMAdABpAHYAZQBTAGUAbABmAACA4VsAQQB1AHQAbwAgAFMAaABlAGwAZgAgAEYAaQBsAGwAZQByACAAdgAwAC4ANAAuADQAXQAgAEwATwBDAEEATAAgAEUATQBQAFQAWQAtAEgAQQBOAEQAIABMAEEAVABDAEgAIABDAE8ATQBQAEwARQBUAEUAIAAtAD4AIABlAG0AcAB0AHkALQBoAGEAbgBkACAAcwB0AGEAdABlACAAcwB0AGEAeQBlAGQAIABzAHQAYQBiAGwAZQA7ACAAYwBvAHIAcgBlAGMAdABpAHYAZQAgAHAAYQBzAHMAZQBzAD0AAYCLWwBBAHUAdABvACAAUwBoAGUAbABmACAARgBpAGwAbABlAHIAIAB2ADAALgA0AC4ANABdACAATABvAGMAYQBsACAAZQBtAHAAdAB5AC0AaABhAG4AZAAgAGwAYQB0AGMAaAAgAGMAbwByAHIAZQBjAHQAaQBvAG4AIABmAGEAaQBsAGUAZAA6ACAAAYCRWwBBAHUAdABvACAAUwBoAGUAbABmACAARgBpAGwAbABlAHIAIAB2ADAALgA0AC4ANABdACAAUgBFAE0ATwBUAEUAIABTAFQAQQBMAEUAIABDAFIAQQBUAEUAIABSAEUAQgBPAFUATgBEACAAaQBnAG4AbwByAGUAZAAgAC0APgAgAG0AaQByAHIAbwByAD0AAR8gAGEAdQB0AGgAbwByAGkAdABhAHQAaQB2AGUAPQAAOy4AIABSAGUAYQBzAHMAZQByAHQAaQBuAGcAIABoAG8AcwB0ACAAcgBlAG0AYQBpAG4AZABlAHIALgAAgI1bAEEAdQB0AG8AIABTAGgAZQBsAGYAIABGAGkAbABsAGUAcgAgAHYAMAAuADQALgA0AF0AIABNAFAAIABSAEUATQBPAFQARQAgAFIARQBBAFMAUwBFAFIAVAAgAHMAdABhAHQAZQAtAD4AYQBsAGwAIAAtAD4AIAByAGUAbQBhAGkAbgBpAG4AZwA9AAGAh1sAQQB1AHQAbwAgAFMAaABlAGwAZgAgAEYAaQBsAGwAZQByACAAdgAwAC4ANAAuADQAXQAgAFIAZQBtAG8AdABlACAAYwByAGEAdABlACAAcgBlAG0AYQBpAG4AZABlAHIAIAByAGUAYQBzAHMAZQByAHQAIABmAGEAaQBsAGUAZAA6ACAAACVtAGEAeABQAHIAbwBkAHUAYwB0AHMATwBuAFMAaABlAGwAZgAAEXMAaABlAGwAZgBNAGEAbgAAI3MAaABlAGwAZgBJAHQAZQBtAE0AYQBuAGEAZwBlAHIAcwAAIWEAbQBvAHUAbgB0AE8AZgBQAHIAbwBkAHUAYwB0AHMAAICdWwBBAHUAdABvACAAUwBoAGUAbABmACAARgBpAGwAbABlAHIAIAB2ADAALgA0AC4ANABdACAAQwBBAFIAVABPAE4AIABkAGUAdABlAGMAdABlAGQALAAgAGIAdQB0ACAAbgBvACAAaQBuAGMAbwBtAHAAbABlAHQAZQAgAHMAaABlAGwAZgAgAHcAYQBzACAAZgBvAHUAbgBkAC4AAF9bAEEAdQB0AG8AIABTAGgAZQBsAGYAIABGAGkAbABsAGUAcgAgAHYAMAAuADQALgA0AF0AIABBAE4AWQAtAFMASABFAEwARgAgAHQAYQByAGcAZQB0ACAALQA+ACAAAWkuACAAUwB0AGEAcgB0AGkAbgBnACAAbgBhAHQAaQB2AGUAIAB0AHIAYQBuAHMAZgBlAHIAIAB3AGkAdABoAG8AdQB0ACAAbwBwAGUAbgBpAG4AZwAgAHMAaABlAGwAZgAgAFUASQAuAAB7WwBBAHUAdABvACAAUwBoAGUAbABmACAARgBpAGwAbABlAHIAIAB2ADAALgA0AC4ANABdACAASQBtAG0AZQBkAGkAYQB0AGUAIABjAGEAcgB0AG8AbgAgAHQAcgBhAG4AcwBmAGUAcgAgAGYAYQBpAGwAZQBkADoAIAAAgINbAEEAdQB0AG8AIABTAGgAZQBsAGYAIABGAGkAbABsAGUAcgAgAHYAMAAuADQALgA0AF0AIABNAFAAIABDAFIAQQBUAEUAIABTAFkATgBDACAAcwB0AGEAdABlAC0APgBhAGwAbAAgAC0APgAgAHIAZQBtAGEAaQBuAGkAbgBnAD0AAYCBWwBBAHUAdABvACAAUwBoAGUAbABmACAARgBpAGwAbABlAHIAIAB2ADAALgA0AC4ANABdACAATABPAEMAQQBMACAAQwBMAEkARQBOAFQAIABDAFIAQQBUAEUAIABTAFkATgBDACAALQA+ACAAcgBlAG0AYQBpAG4AaQBuAGcAPQABNyAAKABuAGEAdABpAHYAZQAgAGkAbgBwAHUAdAAtAD4AaABvAHMAdAAgAHAAYQB0AGgAKQAuAAGBR1sAQQB1AHQAbwAgAFMAaABlAGwAZgAgAEYAaQBsAGwAZQByACAAdgAwAC4ANAAuADQAXQAgAE0AUAAgAEUATQBQAFQAWQAgAEMAUgBBAFQARQAgAFMAWQBOAEMAIABzAHQAYQB0AGUALQA+AGEAbABsACAALQA+ACAAYwBsAGUAYQByAGUAZAAgAGEAcgByAGEAeQBzACAAKwAgAGgAbwBsAGQAaQBuAGcASQBuAGQAZQB4ACAALQAxACAAcwBlAG4AdAAuACAAUABlAGUAcgAgAHYAaQBzAHUAYQBsACAAaABlAGwAcABlAHIAIABwAGUAcgBmAG8AcgBtAHMAIAB0AGgAZQAgAGMAbABpAGUAbgB0ACcAcwAgAGwAbwBjAGEAbAAgAHYAYQBuAGkAbABsAGEAIABVAEkAIABwAGEAcwBzAC4AAYDJWwBBAHUAdABvACAAUwBoAGUAbABmACAARgBpAGwAbABlAHIAIAB2ADAALgA0AC4ANABdACAATQBQACAARQBNAFAAVABZACAAQwBSAEEAVABFACAAUwBZAE4AQwAgAGkAbgBwAHUAdAAtAD4AaABvAHMAdAAgAC0APgAgAGMAbABlAGEAcgBlAGQAIABhAHIAcgBhAHkAcwAgACsAIABoAG8AbABkAGkAbgBnAEkAbgBkAGUAeAAgAC0AMQAgAHMAZQBuAHQALgABgIFbAEEAdQB0AG8AIABTAGgAZQBsAGYAIABGAGkAbABsAGUAcgAgAHYAMAAuADQALgA0AF0AIABFAG0AcAB0AHkAIABjAHIAYQB0AGUAIABtAHUAbAB0AGkAcABsAGEAeQBlAHIAIABzAHkAbgBjACAAZgBhAGkAbABlAGQAOgAgAABFbABvAGMAYQBsACAAbQBvAGQALQBvAHcAbgBlAHIAIABjAHIAYQB0AGUAIAByAGUAYQBjAGgAZQBkACAAegBlAHIAbwABb1sAQQB1AHQAbwAgAFMAaABlAGwAZgAgAEYAaQBsAGwAZQByACAAdgAwAC4ANAAuADQAXQAgAEUATQBQAFQAWQAgAEMAUgBBAFQARQAgAFIARQBNAE8AVgBBAEwAIAAtAD4AIABzAGwAbwB0AD0AARcgAGkAZABDAGwAZQBhAHIAZQBkAD0AAB8gAGEAbQBvAHUAbgB0AEMAbABlAGEAcgBlAGQAPQAAEyAAaQBkAEEAZgB0AGUAcgA9AAAbIABhAG0AbwB1AG4AdABBAGYAdABlAHIAPQAAPSAAaABvAGwAZABpAG4AZwBJAG4AZABlAHgAPQAtADEAIAB2AGkAcwB1AGEAbABIAGkAZABkAGUAbgA9AAF3WwBBAHUAdABvACAAUwBoAGUAbABmACAARgBpAGwAbABlAHIAIAB2ADAALgA0AC4ANABdACAAVgBBAE4ASQBMAEwAQQAgAEMAUgBBAFQARQAgAFMAWQBOAEMAIAAtAD4AIAByAGUAbQBhAGkAbgBpAG4AZwA9AAGAiVsAQQB1AHQAbwAgAFMAaABlAGwAZgAgAEYAaQBsAGwAZQByACAAdgAwAC4ANAAuADQAXQAgAFYAYQBuAGkAbABsAGEAIABjAHIAYQB0AGUALQBzAHQAYQB0AGUAIABmAGkAbgBhAGwAaQB6AGEAdABpAG8AbgAgAGYAYQBpAGwAZQBkADoAIAABZVsAQQB1AHQAbwAgAFMAaABlAGwAZgAgAEYAaQBsAGwAZQByACAAdgAwAC4ANAAuADQAXQAgAEEAVQBUAE8AIABzAHQAbwBjAGsAZQBkACAAMQAgAGkAdABlAG0AIAAtAD4AIAABHSAAfAAgAHMAaABlAGwAZgAgAHMAbABvAHQAIAAAQyAAKAByAGUAbQBvAHQAZQAgAHMAdABhAGwAZQAgAG0AaQByAHIAbwByACAAcgBlAGEAcwBzAGUAcgB0AGUAZAApAACAvVsAQQB1AHQAbwAgAFMAaABlAGwAZgAgAEYAaQBsAGwAZQByACAAdgAwAC4ANAAuADQAXQAgAFMAQQBGAEUAVABZACAAUwBUAE8AUAA6ACAAcwBoAGUAbABmACAAZwBhAGkAbgBlAGQAIABhAG4AIABpAHQAZQBtACAAYgB1AHQAIABjAHIAYQB0AGUAIABjAG8AdQBuAHQAIABkAGkAZAAgAG4AbwB0ACAAZABlAGMAcgBlAGEAcwBlAC4AAIC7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AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAMAAAAwAAACwPAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=");
	}

	private void AddBackend(string key, string path)
	{
		try
		{
			Backend backend = Backend.Load(path);
			if (backend != null)
			{
				_backends[key] = backend;
				MelonLogger.Msg("[SAM Mod Menu] Backend ready: " + key);
			}
			else
			{
				MelonLogger.Warning("[SAM Mod Menu] Backend missing/unusable: " + key);
			}
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[SAM Mod Menu] Backend load failed (" + key + "): " + ex.Message);
		}
	}

	private void RunBackendUpdates()
	{
		InvokeBackendUpdate("restock", _autoRestock);
		InvokeBackendUpdate("limbs", _autoCleanLimbs);
		InvokeBackendUpdate("blood", _autoCleanBlood);
		InvokeBackendUpdate("doppel", _doppelDetector);
	}

	private void InvokeBackendUpdate(string key, bool enabled)
	{
		if (enabled && _backends.TryGetValue(key, out var value))
		{
			value.Update();
		}
	}

	private void InvokeBackendGui(string key)
	{
		if (_backends.TryGetValue(key, out var value))
		{
			value.Gui();
		}
	}

	private static Type FindLoadedType(string shortName)
	{
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		foreach (Assembly assembly in assemblies)
		{
			try
			{
				Type type = assembly.GetType(shortName, throwOnError: false) ?? assembly.GetType("Il2Cpp." + shortName, throwOnError: false);
				if (type != null)
				{
					return type;
				}
				Type type2 = GetLoadableTypes(assembly).FirstOrDefault((Type t) => string.Equals(t.Name, shortName, StringComparison.OrdinalIgnoreCase));
				if (type2 != null)
				{
					return type2;
				}
			}
			catch
			{
			}
		}
		return null;
	}

	private static object ReadMember(object target, string name)
	{
		if (target == null)
		{
			return null;
		}
		try
		{
			Type type = target.GetType();
			PropertyInfo property = type.GetProperty(name, BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (property != null && property.CanRead)
			{
				return property.GetValue(target, null);
			}
			FieldInfo field = type.GetField(name, BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (field != null)
			{
				return field.GetValue(target);
			}
		}
		catch
		{
		}
		return null;
	}

	private static object ReadStaticMember(Type type, string name)
	{
		if (type == null)
		{
			return null;
		}
		try
		{
			PropertyInfo property = type.GetProperty(name, BindingFlags.IgnoreCase | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (property != null && property.CanRead)
			{
				return property.GetValue(null, null);
			}
			FieldInfo field = type.GetField(name, BindingFlags.IgnoreCase | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (field != null)
			{
				return field.GetValue(null);
			}
		}
		catch
		{
		}
		return null;
	}

	private static bool SetMember(object target, string name, object value)
	{
		if (target == null)
		{
			return false;
		}
		try
		{
			Type type = target.GetType();
			PropertyInfo property = type.GetProperty(name, BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (property != null && property.CanWrite)
			{
				property.SetValue(target, ConvertForType(value, property.PropertyType), null);
				return true;
			}
			FieldInfo field = type.GetField(name, BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (field != null)
			{
				field.SetValue(target, ConvertForType(value, field.FieldType));
				return true;
			}
		}
		catch
		{
		}
		return false;
	}

	private static bool SetStaticMember(Type t, string name, object value)
	{
		try
		{
			PropertyInfo property = t.GetProperty(name, BindingFlags.IgnoreCase | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (property != null && property.CanWrite)
			{
				property.SetValue(null, ConvertForType(value, property.PropertyType), null);
				return true;
			}
			FieldInfo field = t.GetField(name, BindingFlags.IgnoreCase | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (field != null)
			{
				field.SetValue(null, ConvertForType(value, field.FieldType));
				return true;
			}
		}
		catch
		{
		}
		return false;
	}

	private static object TryInvokeStaticZeroArg(Type type, string methodName)
	{
		if (type == null)
		{
			return null;
		}
		try
		{
			MethodInfo methodInfo = type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault((MethodInfo x) => string.Equals(x.Name, methodName, StringComparison.OrdinalIgnoreCase) && x.GetParameters().Length == 0);
			return (methodInfo == null) ? null : methodInfo.Invoke(null, null);
		}
		catch
		{
			return null;
		}
	}

	private static void TryInvokeZeroArg(object target, string methodName)
	{
		if (target == null)
		{
			return;
		}
		try
		{
			MethodInfo methodInfo = target.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault((MethodInfo x) => string.Equals(x.Name, methodName, StringComparison.OrdinalIgnoreCase) && x.GetParameters().Length == 0);
			if (methodInfo != null)
			{
				methodInfo.Invoke(target, null);
			}
		}
		catch
		{
		}
	}

	private static bool TryInvokeNumericArg(object target, string methodName, double value)
	{
		if (target == null)
		{
			return false;
		}
		try
		{
			MethodInfo[] array = (from x in target.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
				where string.Equals(x.Name, methodName, StringComparison.OrdinalIgnoreCase) && x.GetParameters().Length == 1
				select x).ToArray();
			for (int num = 0; num < array.Length; num++)
			{
				ParameterInfo parameterInfo = array[num].GetParameters()[0];
				if (IsNumericType(parameterInfo.ParameterType))
				{
					try
					{
						array[num].Invoke(target, new object[1] { ConvertForType(value, parameterInfo.ParameterType) });
						return true;
					}
					catch
					{
					}
				}
			}
		}
		catch
		{
		}
		return false;
	}

	private static object ConvertForType(object value, Type type)
	{
		if (value == null)
		{
			return null;
		}
		Type type2 = Nullable.GetUnderlyingType(type) ?? type;
		if (type2.IsInstanceOfType(value))
		{
			return value;
		}
		if (type2.IsEnum)
		{
			return Enum.ToObject(type2, Convert.ToInt32(value));
		}
		return Convert.ChangeType(value, type2);
	}

	private static bool IsNumeric(object value)
	{
		if (value == null)
		{
			return false;
		}
		TypeCode typeCode = Type.GetTypeCode(value.GetType());
		if (typeCode != TypeCode.Byte && typeCode != TypeCode.SByte && typeCode != TypeCode.Int16 && typeCode != TypeCode.UInt16 && typeCode != TypeCode.Int32 && typeCode != TypeCode.UInt32 && typeCode != TypeCode.Int64 && typeCode != TypeCode.UInt64 && typeCode != TypeCode.Single && typeCode != TypeCode.Double)
		{
			return typeCode == TypeCode.Decimal;
		}
		return true;
	}

	private static double ToDouble(object value, double fallback)
	{
		try
		{
			return (value == null) ? fallback : Convert.ToDouble(value);
		}
		catch
		{
			return fallback;
		}
	}

	private static int ToInt(object value, int fallback)
	{
		try
		{
			return (value == null) ? fallback : Convert.ToInt32(value);
		}
		catch
		{
			return fallback;
		}
	}

	private static bool ToBool(object value)
	{
		try
		{
			return value != null && Convert.ToBoolean(value);
		}
		catch
		{
			return false;
		}
	}

	private static int GetUnityInstanceId(object obj)
	{
		try
		{
			Object val = (Object)((obj is Object) ? obj : null);
			if (val != null)
			{
				return val.GetInstanceID();
			}
			MethodInfo method = obj.GetType().GetMethod("GetInstanceID", BindingFlags.Instance | BindingFlags.Public);
			if (method != null)
			{
				return Convert.ToInt32(method.Invoke(obj, null));
			}
		}
		catch
		{
		}
		return obj?.GetHashCode() ?? 0;
	}

	private static bool IsUnityObjectAlive(object obj)
	{
		if (obj == null)
		{
			return false;
		}
		try
		{
			Object val = (Object)((obj is Object) ? obj : null);
			return val == null || val != null;
		}
		catch
		{
			return true;
		}
	}

	private static string SafeName(object obj)
	{
		try
		{
			MonoBehaviour val = (MonoBehaviour)((obj is MonoBehaviour) ? obj : null);
			if (val != null && ((Component)val).gameObject != null)
			{
				return ((Component)val).gameObject.name;
			}
			return obj.GetType().FullName;
		}
		catch
		{
			return "unknown";
		}
	}
}
