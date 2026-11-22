using UnityEngine;

public class MovementContext
{
    private PlayerStateMachine _psm;
    private PlayerMovementSSettings _settings;
    public MovementContext(PlayerStateMachine psm, PlayerMovementSSettings settings)
    {
        _psm = psm;
        _settings = settings;
    }

    public PlayerStateMachine Psm => _psm;

    public float AirDrag => _settings.AirDrag;
    public float GroundFriction => _settings.GroundFriction;
    public float GroundDriftF => _settings.GroundDriftF;
    public float SlideFriction => _settings.SlideFriction;
    public float SlideDriftF => _settings.SlideDriftF;
    public float RollFriction => _settings.RollFriction;
    public float RollDriftF => _settings.RollDriftF;
    public float WallRunFriction => _settings.WallRunFriction;
    public float WallRunDriftF => _settings.WallRunDriftF;
    public float UpRunFriction => _settings.UpRunFriction;
    public float UpRunDriftF => _settings.UpRunDriftF;
    public float DownRunFriction => _settings.DownRunFriction;
    public float DownRunDriftF => _settings.DownRunDriftF;
    public float GrindFriction => _settings.GrindFriction;
    public float GrindDriftF => _settings.GrindDriftF;
    public float ProneFriction => _settings.ProneFriction;
    public float ProneDriftF => _settings.ProneDriftF;
    public float DefaultMovSpeed => _settings.DefaultMovSpeed;
    public float VdownSpeed => _settings.VdownSpeed;
    public float VupSpeed => _settings.VupSpeed;
    public float ProneSpeed => _settings.ProneSpeed;
}
