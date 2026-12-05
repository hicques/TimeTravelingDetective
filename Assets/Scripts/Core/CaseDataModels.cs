using System;
using System.Collections.Generic;

[Serializable]
public class CaseDatabase
{
    public List<string> initialTrueFlags = new();
    public List<EraData> eras = new();
    public List<EvidenceData> evidence = new();
    public List<DeductionData> deductions = new();
}

[Serializable]
public class EraData
{
    public string id;
    public int year;
    public string name;
    public string unlock_flag;
    public bool is_starting_era;
}

[Serializable]
public class EvidenceData
{
    public string id;
    public string era;
    public string name;
    public string category;
    public List<string> requires_flags = new();
    public List<string> sets_flags_on_inspect = new();
    public string summary;
}

[Serializable]
public class DeductionData
{
    public string id;
    public string chain;
    public List<string> inputs = new();
    public List<string> requires_flags = new();
    public string conclusion;
    public List<string> sets_flags = new();
    public bool is_gate;
}