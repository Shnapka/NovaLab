[System.Serializable]
public class MeasurementDTO
{
    public float height_meters;
    public float time_seconds;
}

[System.Serializable]
public class ExperimentDTO
{
    public string student_id;
    public string experiment_status;
    public MeasurementDTO[] measurements;
}