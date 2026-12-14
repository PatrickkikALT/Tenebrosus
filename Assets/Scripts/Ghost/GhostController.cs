using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

public class GhostController : MonoBehaviour
{
    [Header("Setup")] [SerializeField] private GhostType[] possibleTypes;

    [SerializeField] private Room[] rooms;
    [SerializeField] private Transform player;
    [SerializeField] private Transform playerHead;
    [SerializeField] private PlayerInteractor interactor;
    [SerializeField] private NavMeshAgent agent;
    [SerializeField] private Renderer visual;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private Hud hud;
    [SerializeField] private HeadCamera headCamera;
    [SerializeField] private Sanity sanity;
    [SerializeField] private AudioSource tellSource;

    [Header("Ghost Orbs")] [SerializeField]
    private Renderer[] orbs;

    [SerializeField] private float orbRadius = 1.2f;
    [SerializeField] private float orbSpeed = 0.4f;
    [SerializeField] private float orbBob = 0.4f;

    [Header("Wandering")] [SerializeField] private float wanderSpeed = 0.6f;

    [SerializeField] private Vector2 wanderIntervalRange = new(3f, 8f);
    [SerializeField] private float navSampleDistance = 2f;

    [Header("Activity")] [SerializeField] private Vector2 calmIntervalRange = new(35f, 70f);

    [SerializeField] private Vector2 frenziedIntervalRange = new(6f, 14f);
    [SerializeField] private float throwForce = 3f;
    [SerializeField] private float glimpseDuration = 0.4f;

    [Header("Sanity")] [SerializeField] private float activitySanityLoss = 3f;

    [Header("Rage")] [SerializeField] [Range(0f, 1f)] private float rageInsanity = 0.35f;

    [SerializeField] private float rageHuntSanity = 25f;

    [Header("Tether")] [SerializeField] private float tetherDistance = 6f;

    [SerializeField] private float tetherStrainInterval = 8f;
    [SerializeField] private float tetherSanityLoss = 5f;

    [Header("Hunt")] [SerializeField] private float huntSanity = 40f;

    [SerializeField] [Range(0f, 1f)] private float maxHuntChance = 0.6f;
    [SerializeField] private float huntCooldown = 60f;
    [SerializeField] private float huntDuration = 20f;

    [SerializeField] private float huntSpeed = 2.5f;
    [SerializeField] private float searchSpeed = 0.8f;
    [SerializeField] private float catchDistance = 1f;

    [Header("Sight")] [SerializeField] private float sightRange = 12f;

    [SerializeField] private float eyeHeight = 1.5f;

    [SerializeField] [Range(0f, 360f)] private float sightAngle = 110f;
    [SerializeField] private float senseRange = 1.5f;
    [SerializeField] private LayerMask sightMask = ~0;

    [Header("Searching")] [SerializeField] private int roomSweepPoints = 2;
    [SerializeField] private float spotCheckDuration = 1.5f;
    [SerializeField] private Vector2 lingerRange = new(0.1f, 0.6f);

    [Header("Chase")] [SerializeField] private float maxChaseSpeedMultiplier = 1.6f;

    [SerializeField] private float chaseRampDuration = 8f;

    [Header("Hearing")] [SerializeField] private VoiceRecognition voice;

    [SerializeField] private Movement movement;
    [SerializeField] private float voiceHearRange = 10f;
    [SerializeField] private float footstepHearRange = 4f;

    [Header("Electronics")] [SerializeField] private Flashlight flashlight;

    [SerializeField] private float electronicsRange = 8f;
    [SerializeField] private float interferenceRange = 10f;

    [Header("Hunt Presence")] [SerializeField] private AudioSource huntAudio;

    [SerializeField] private AudioClip spottedClip;
    [SerializeField] private float spottedResetDelay = 1f;
    [SerializeField] private Vector2 huntBedVolumeRange = new(0.4f, 1f);
    [SerializeField] private AudioSource footstepSource;
    [SerializeField] private AudioClip leftFootstep;
    [SerializeField] private AudioClip rightFootstep;
    [SerializeField] private Vector2 strideLengthRange = new(0.7f, 1.4f);
    [SerializeField] private Vector2 footstepVolumeRange = new(0.5f, 1f);
    [SerializeField] private Vector2 footstepPitchRange = new(0.92f, 1.08f);
    [SerializeField] [Range(0f, 0.5f)] private float strideVariation = 0.1f;

    [SerializeField] private Vector2 blinkVisibleRange = new(0.15f, 0.6f);
    [SerializeField] private Vector2 blinkHiddenRange = new(0.05f, 0.3f);

    [Header("Evidence")] [SerializeField] private float emfRange = 1.5f;

    [SerializeField] private float emfDuration = 20f;
    [SerializeField] [Range(0f, 1f)] private float emf5Chance = 0.35f;
    [SerializeField] private float outsideTemperature = 12f;
    [SerializeField] private float remPodRange = 2.5f;
    [SerializeField] [Range(0f, 1f)] private float evpChance = 0.5f;

    [SerializeField] private string[] evpResponses =
        { "...behind you...", "...leave...", "...here...", "...mine...", "...so cold...", "...get out..." };

    private readonly List<(Vector3 position, int level, float until)> _emfSources = new();
    private readonly List<Room> _visitedRooms = new();
    private float _nextActivityTime;
    private float _nextHuntTime;
    private float _nextWanderTime;

    private bool _sawPlayer;
    private Room _sweepRoom;
    private int _sweepPointsLeft;
    private bool _lingered;
    private float _lingerUntil;
    private float _chaseTime;
    private float _nextBlinkTime;
    private float _stepDistance;
    private float _strideScale = 1f;
    private float _lastSeenTime = float.NegativeInfinity;
    private bool _leftFoot;
    private HidingSpot _checkingSpot;
    private float _checkUntil;
    private bool _exorcising;
    private float _nextAmbientTime;
    private int _rage;
    private bool _strained;
    private float _nextStrainTime;

    public GhostType Type { get; private set; }
    public Room HauntedRoom { get; private set; }
    public HauntableObject BoundObject { get; private set; }
    public float PlayerSanity => sanity.Value;
    public bool IsHunting { get; private set; }
    public bool IsBanished { get; private set; }

    public static Action<bool> SwitchHuntMode;

    private bool Arrived =>
        !agent.pathPending && (!agent.hasPath || agent.remainingDistance <= agent.stoppingDistance);

    private void Start()
    {
        Type = possibleTypes[Random.Range(0, possibleTypes.Length)];
        Room[] candidates = Array.FindAll(rooms, room => room.Hauntables.Length > 0 && room.CanHaunt);
        HauntedRoom = candidates[Random.Range(0, candidates.Length)];
        BoundObject = HauntedRoom.Hauntables[Random.Range(0, HauntedRoom.Hauntables.Length)];
        if (Type.Has(EvidenceType.UvPrints))
            BoundObject.ShowUvPrints();
        TryGetRoomPoint(HauntedRoom, out Vector3 start);
        agent.Warp(start);
        agent.speed = wanderSpeed;
        visual.enabled = false;
        ScheduleActivity();
        ScheduleAmbient();
    }

    private void Update()
    {
        UpdateOrbs();
        if (IsBanished || _exorcising || !gameManager.IsPlaying) return;
        UpdateTether();
        if (IsHunting)
        {
            HuntPlayer();
            return;
        }

        Wander();
        PlayAmbient();
        Keyboard keyboard = Keyboard.current;
        
        if (keyboard.f4Key.wasPressedThisFrame)
        {
            Debug.Log("Forcing hunt");
            StartCoroutine(Hunt());
        }
        if (Time.time < _nextActivityTime) return;
        if (ShouldHunt())
            StartCoroutine(Hunt());
        else if (Type.OmenClip != null)
            StartCoroutine(OmenThenAct());
        else
            DoActivity();
        ScheduleActivity();
    }

    public Room FindRoom(Vector3 position)
    {
        foreach (Room room in rooms)
            if (room.Contains(position))
                return room;
        return null;
    }

    public int GetEmfLevel(Vector3 position)
    {
        int level = 1;
        if (IsBanished) return level;
        foreach ((Vector3 sourcePosition, int sourceLevel, float until) in _emfSources)
            if (Time.time < until && Vector3.Distance(position, sourcePosition) < emfRange)
                level = Mathf.Max(level, sourceLevel);
        return level;
    }

    public float GetTemperature(Vector3 position)
    {
        Room room = FindRoom(position);
        if (room == null) return outsideTemperature;
        if (room == HauntedRoom && !IsBanished)
            return Type.Has(EvidenceType.Freezing) ? Random.Range(-4f, -0.5f) : Random.Range(5f, 10f);
        return room.BaseTemperature + Random.Range(-0.5f, 0.5f);
    }

    public bool TryGetEvpResponse(Vector3 position, out string response)
    {
        response = null;
        if (IsBanished || !Type.Has(EvidenceType.Evp) || !HauntedRoom.Contains(position) || Random.value > evpChance)
            return false;
        string[] responses = Type.EvpResponses.Length > 0 ? Type.EvpResponses : evpResponses;
        response = responses[Random.Range(0, responses.Length)];
        return true;
    }

    public bool TriggersRemPod(Vector3 position)
    {
        return !IsBanished && Type.Has(EvidenceType.RemPod) &&
               Vector3.Distance(transform.position, position) < remPodRange;
    }

    public void RitualBacklash(float sanityLoss)
    {
        if (IsBanished) return;
        StartCoroutine(Flicker(HauntedRoom, 2f));
        if (Type.ThrowWeight > 0f) ThrowSomething();
        LeaveEmf(BoundObject.transform.position);
        sanity.Drain(sanityLoss);
        _nextActivityTime = Time.time;
    }

    public void Enrage(float sanityLoss)
    {
        _rage++;
        RitualBacklash(sanityLoss);
        _nextHuntTime = Time.time;
    }

    public void BeginBanishment(Vector3 position)
    {
        StopAllCoroutines();
        _exorcising = true;
        IsHunting = false;
        foreach (Room room in rooms)
            room.RestoreLights();
        agent.enabled = false;
        huntAudio.Stop();
        flashlight.SetInterference(false);
        transform.position = position;
        visual.enabled = true;
    }

    private void UpdateTether()
    {
        bool strained = HauntedRoom.DistanceTo(BoundObject.transform.position) > tetherDistance;
        if (strained != _strained)
        {
            _strained = strained;
            _nextStrainTime = Time.time;
        }

        if (!_strained || Time.time < _nextStrainTime) return;
        _nextStrainTime = Time.time + tetherStrainInterval;
        RitualBacklash(tetherSanityLoss);
    }

    private void Wander()
    {
        if (Time.time < _nextWanderTime) return;
        _nextWanderTime = Time.time + Random.Range(wanderIntervalRange.x, wanderIntervalRange.y);
        if (TryGetRoomPoint(HauntedRoom, out Vector3 point))
            agent.SetDestination(point);
    }

    private bool TryGetRoomPoint(Room room, out Vector3 point)
    {
        return TrySamplePoint(room.RandomPoint(0f), out point);
    }

    private bool TrySamplePoint(Vector3 position, out Vector3 point)
    {
        bool found = NavMesh.SamplePosition(position, out NavMeshHit hit, navSampleDistance, NavMesh.AllAreas);
        point = hit.position;
        return found;
    }

    private void UpdateOrbs()
    {
        bool visible = !IsBanished && Type.Has(EvidenceType.GhostOrb) && headCamera.NightVisionActive;
        for (int i = 0; i < orbs.Length; i++)
        {
            orbs[i].enabled = visible;
            if (!visible) continue;
            float angle = Time.time * orbSpeed + i * Mathf.PI * 2f / orbs.Length;
            orbs[i].transform.position = transform.position + new Vector3(
                Mathf.Cos(angle) * orbRadius,
                Mathf.Sin(Time.time * 0.7f + i) * orbBob,
                Mathf.Sin(angle) * orbRadius);
        }
    }

    private bool ShouldHunt()
    {
        float threshold = huntSanity + _rage * rageHuntSanity;
        if (sanity.Value > threshold || Time.time < _nextHuntTime) return false;
        return Random.value < Mathf.Lerp(maxHuntChance, 0f, sanity.Value / threshold);
    }

    private void ScheduleActivity()
    {
        float insanity = Mathf.Clamp01(sanity.Insanity + _rage * rageInsanity);
        float min = Mathf.Lerp(calmIntervalRange.x, frenziedIntervalRange.x, insanity);
        float max = Mathf.Lerp(calmIntervalRange.y, frenziedIntervalRange.y, insanity);
        _nextActivityTime = Time.time + Random.Range(min, max) / Type.ActivityRate;
    }

    private void ScheduleAmbient()
    {
        _nextAmbientTime = Time.time + Random.Range(Type.AmbientInterval.x, Type.AmbientInterval.y);
    }

    private void PlayAmbient()
    {
        if (Type.AmbientClip == null || Time.time < _nextAmbientTime) return;
        tellSource.PlayOneShot(Type.AmbientClip);
        ScheduleAmbient();
    }

    private IEnumerator OmenThenAct()
    {
        for (int i = 0; i < Type.OmenRepeats; i++)
        {
            tellSource.PlayOneShot(Type.OmenClip);
            yield return new WaitForSeconds(Type.OmenInterval);
        }

        if (!IsHunting) DoActivity();
    }

    private void LeaveEmf(Vector3 position)
    {
        _emfSources.RemoveAll(source => Time.time >= source.until);
        int level = Type.Has(EvidenceType.Emf5) && Random.value < emf5Chance ? 5 : Random.Range(2, 5);
        _emfSources.Add((position, level, Time.time + emfDuration));
    }

    private void DoActivity()
    {
        if (HauntedRoom.Contains(player.position))
            sanity.Drain(activitySanityLoss);
        LeaveEmf(transform.position);
        float roll = Random.value *
                     (Type.FlickerWeight + Type.ThrowWeight + Type.LightsOffWeight + Type.GlimpseWeight);
        if ((roll -= Type.FlickerWeight) < 0f)
            StartCoroutine(Flicker(HauntedRoom, 1.5f));
        else if ((roll -= Type.ThrowWeight) < 0f)
            ThrowSomething();
        else if ((roll -= Type.LightsOffWeight) < 0f && HauntedRoom.LightsOn)
            HauntedRoom.SetLights(false);
        else if (roll < 0f)
            StartCoroutine(Flicker(HauntedRoom, 1.5f));
        else
            StartCoroutine(Glimpse());
    }

    private void ThrowSomething()
    {
        Rigidbody body = HauntedRoom.Throwables[Random.Range(0, HauntedRoom.Throwables.Length)];
        float force = throwForce * Type.ThrowForceMultiplier;
        body.AddForce((Random.insideUnitSphere + Vector3.up).normalized * force, ForceMode.Impulse);
        body.AddTorque(Random.insideUnitSphere * force, ForceMode.Impulse);
        LeaveEmf(body.position);
    }

    private IEnumerator Glimpse()
    {
        visual.enabled = true;
        yield return new WaitForSeconds(glimpseDuration);
        if (!IsHunting)
            visual.enabled = false;
    }

    private IEnumerator Flicker(Room room, float duration)
    {
        float end = Time.time + duration;
        while (Time.time < end)
        {
            foreach (Light roomLight in room.Lights)
                roomLight.enabled = Random.value > 0.5f;
            yield return new WaitForSeconds(Random.Range(0.05f, 0.25f));
        }

        room.RestoreLights();
    }

    private IEnumerator Hunt()
    {
        IsHunting = true;
        SwitchHuntMode?.Invoke(true);
        hud.ShowMessage(HudMessageId.HuntStarted);
        float duration = huntDuration * Type.HuntDurationMultiplier;
        foreach (Room room in rooms)
            StartCoroutine(Flicker(room, duration));
        huntAudio.Play();
        _sawPlayer = false;
        _chaseTime = 0f;
        _nextBlinkTime = 0f;
        _checkingSpot = null;
        _visitedRooms.Clear();
        _sweepRoom = null;
        _sweepPointsLeft = 0;
        _lingered = true;
        _lingerUntil = 0f;
        agent.ResetPath();
        yield return new WaitForSeconds(duration);
        SwitchHuntMode?.Invoke(false);
        EndHuntEffects();
        IsHunting = false;
        _nextHuntTime = Time.time + huntCooldown;
        _nextWanderTime = 0f;
        agent.speed = wanderSpeed;
        if (TryGetRoomPoint(HauntedRoom, out Vector3 point))
            agent.Warp(point);
        if (gameManager.IsPlaying)
            hud.ShowMessage(HudMessageId.HuntEnded);
    }

    private void EndHuntEffects()
    {
        visual.enabled = false;
        huntAudio.Stop();
        flashlight.SetInterference(false);
    }

    private void HuntPlayer()
    {
        UpdateBlink();
        UpdateHuntAudio();
        float distance = Vector3.Distance(transform.position, playerHead.position);
        flashlight.SetInterference(distance <= interferenceRange);

        bool sees = CanSeePlayer();
        if (sees && !_sawPlayer && Time.time - _lastSeenTime > spottedResetDelay)
            tellSource.PlayOneShot(spottedClip);
        if (sees) _lastSeenTime = Time.time;
        _chaseTime = sees ? _chaseTime + Time.deltaTime : 0f;
        if (sees)
            Pursue(huntSpeed * Mathf.Lerp(1f, maxChaseSpeedMultiplier, _chaseTime / chaseRampDuration));
        else if (interactor.IsHidden && (_sawPlayer || CanSensePlayer(distance)))
            CheckHidingSpot(interactor.HidingSpot, _sawPlayer ? huntSpeed : searchSpeed);
        else if (!interactor.IsHidden && CanSensePlayer(distance))
            Pursue(searchSpeed);
        _sawPlayer = sees;

        if (!interactor.IsHidden && FlatDistance(transform.position, player.position) <= catchDistance)
        {
            Catch("The ghost caught you.");
            return;
        }

        if (sees) return;
        if (_checkingSpot != null)
        {
            UpdateCheck();
            return;
        }

        if (!Arrived) return;
        if (!_lingered)
        {
            _lingered = true;
            _lingerUntil = Time.time + Random.Range(lingerRange.x, lingerRange.y);
        }

        if (Time.time < _lingerUntil) return;
        Patrol();
    }
    

    private void UpdateHuntAudio()
    {
        float speed = agent.velocity.magnitude;
        float intensity = Mathf.Clamp01(speed / (huntSpeed * maxChaseSpeedMultiplier * Type.HuntSpeedMultiplier));
        huntAudio.volume = Mathf.Lerp(huntBedVolumeRange.x, huntBedVolumeRange.y, intensity);
        _stepDistance += speed * Time.deltaTime;
        if (_stepDistance < Mathf.Lerp(strideLengthRange.x, strideLengthRange.y, intensity) * _strideScale) return;
        _stepDistance = 0f;
        _strideScale = 1f + Random.Range(-strideVariation, strideVariation);
        _leftFoot = !_leftFoot;
        footstepSource.pitch = Random.Range(footstepPitchRange.x, footstepPitchRange.y);
        footstepSource.PlayOneShot(_leftFoot ? leftFootstep : rightFootstep,
            Mathf.Lerp(footstepVolumeRange.x, footstepVolumeRange.y, intensity) * Random.Range(0.85f, 1f));
    }

    private void UpdateBlink()
    {
        if (Time.time < _nextBlinkTime) return;
        visual.enabled = !visual.enabled;
        Vector2 range = visual.enabled ? blinkVisibleRange : blinkHiddenRange;
        _nextBlinkTime = Time.time + Random.Range(range.x, range.y);
    }

    private bool CanSensePlayer(float distance)
    {
        if (voice.IsSpeaking && distance <= voiceHearRange) return true;
        if (!interactor.IsHidden && movement.Input != Vector2.zero && distance <= footstepHearRange) return true;
        return UsingElectronics() && distance <= electronicsRange;
    }

    private bool UsingElectronics()
    {
        return flashlight.IsOn || headCamera.NightVisionActive || interactor.Held is Tool { IsOn: true };
    }

    private void Pursue(float speed)
    {
        _checkingSpot = null;
        _visitedRooms.Clear();
        _lingered = false;
        Room room = FindRoom(player.position);
        if (room != null)
            SweepRoom(room);
        else
            _sweepPointsLeft = 0;
        agent.speed = speed * Type.HuntSpeedMultiplier;
        agent.SetDestination(player.position);
    }

    private void CheckHidingSpot(HidingSpot spot, float speed)
    {
        if (_checkingSpot == spot) return;
        BeginCheck(spot);
        agent.speed = speed * Type.HuntSpeedMultiplier;
    }

    private bool CanSeePlayer()
    {
        if (interactor.IsHidden) return false;
        Vector3 eye = transform.position + Vector3.up * (eyeHeight - agent.baseOffset);
        Vector3 toPlayer = playerHead.position - eye;
        float distance = toPlayer.magnitude;
        if (distance > sightRange) return false;
        Vector3 flatToPlayer = new(toPlayer.x, 0f, toPlayer.z);
        if (distance > senseRange && Vector3.Angle(transform.forward, flatToPlayer) > sightAngle * 0.5f) return false;
        bool visible = !Physics.Raycast(eye, toPlayer / distance, out RaycastHit hit, distance, sightMask,
                           QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(player);
        Debug.DrawLine(eye, visible ? playerHead.position : hit.point, visible ? Color.green : Color.red);
        return visible;
    }

    private void Patrol()
    {
        agent.speed = searchSpeed * Type.HuntSpeedMultiplier;
        _lingered = false;
        if (_sweepPointsLeft <= 0)
            SweepRoom(NextRoom());

        _sweepPointsLeft--;
        if (TryGetRoomPoint(_sweepRoom, out Vector3 point))
            agent.SetDestination(point);
    }

    private void SweepRoom(Room room)
    {
        _sweepRoom = room;
        _sweepPointsLeft = roomSweepPoints;
        if (!_visitedRooms.Contains(room))
            _visitedRooms.Add(room);
    }

    private Room NextRoom()
    {
        if (_visitedRooms.Count >= rooms.Length)
        {
            _visitedRooms.Clear();
            if (_sweepRoom != null)
                _visitedRooms.Add(_sweepRoom);
        }

        Room nearest = null;
        Room secondNearest = null;
        float nearestDistance = float.MaxValue;
        float secondDistance = float.MaxValue;
        foreach (Room room in rooms)
        {
            if (_visitedRooms.Contains(room)) continue;
            float distance = room.DistanceTo(transform.position);
            if (distance < nearestDistance)
            {
                secondNearest = nearest;
                secondDistance = nearestDistance;
                nearest = room;
                nearestDistance = distance;
            }
            else if (distance < secondDistance)
            {
                secondNearest = room;
                secondDistance = distance;
            }
        }

        if (nearest == null) return _sweepRoom;
        return secondNearest != null && Random.value < 0.5f ? secondNearest : nearest;
    }

    private void BeginCheck(HidingSpot spot)
    {
        _checkingSpot = spot;
        _checkUntil = 0f;
        agent.SetDestination(spot.ExitPoint.position);
    }

    private void UpdateCheck()
    {
        if (_checkUntil == 0f)
        {
            if (Arrived)
                _checkUntil = Time.time + spotCheckDuration;
            return;
        }

        if (Time.time < _checkUntil) return;
        if (interactor.HidingSpot == _checkingSpot)
        {
            Catch("The ghost found your hiding spot.");
            return;
        }

        _checkingSpot = null;
        _lingered = true;
        _lingerUntil = 0f;
    }

    private void Catch(string reason)
    {
        agent.isStopped = true;
        huntAudio.Stop();
        flashlight.SetInterference(false);
        visual.enabled = true;
        gameManager.Lose(reason);
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        return Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
    }

    public void Banish()
    {
        StopAllCoroutines();
        _exorcising = false;
        IsBanished = true;
        IsHunting = false;
        agent.enabled = false;
        EndHuntEffects();
        foreach (Room room in rooms)
            room.RestoreLights();
        gameManager.Win(Type.GhostName, BoundObject.DisplayName);
    }
}