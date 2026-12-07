using CodependantModules.Simulation;
using System;
using System.Threading.Tasks;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static float InputCost;
    private readonly float startInputCost = 5f;

    public static event Action OnSimulationStart;
    public event Action OnImpulseApplied;

    public SimulationCore Simulation => simulation;
    public ScoreManager ScoreManager => scoreManager;
    public TimeController TimeController => timeController;
    public float BakeProgress => planetBaker.Progress;

    [SerializeField] private InitialState initialValues;

    [SerializeField] private float playersImpulseValue = 0.1f;
    [SerializeField] private TimeController timeController;
    [SerializeField] private PlanetHeightBaker planetBaker;
    [SerializeField] private SaveThumbnailGenerator saveThumbnailGenerator;

    [SerializeField] private bool isRandom;

    private SimulationCore simulation;
    
    private ScoreManager scoreManager;

    [Header("Testing")]
    [SerializeField] private int applyImpulseOverrideIndex = 0;

    private void Awake()
    {
        

        // pause the simulation until the planet's height map is baked
        timeController.HandlePlay();

        // set the input cost
        InputCost = startInputCost;
    }

    private void OnDestroy()
    {
        planetBaker.OnBakeCompleted -= SimulationStart;
    }

    private void Update()
    {
        if(!timeController.IsPaused)
            NextStep();
    }

    public void ApplyImpulse(int valueId)
    {
        simulation.ApplyImpulse(valueId, playersImpulseValue);
        OnImpulseApplied?.Invoke();
        InputCost++;
    }

    public void NewPlanet()
    {
        CreateNewSimulation();
        planetBaker.StartBakeAsync();
    }

    public async void LoadPlanet(string slotName ="Test_Slot")
    {
        //var task = Task.Run(() => SaveManager.LoadAsync(slotName));
        //await task;

        var loadedPlanet = await SaveManager.LoadAsync(slotName);

        if (loadedPlanet == null)
        {
            Debug.LogWarning($"There was no save with the slotName: {slotName}");
            return;
        }
            

        var loadedSlot = loadedPlanet;
        planetBaker.SetTexture(loadedSlot.Texture);
        // initiate the modules registry
        var moduleRegistry = new ModuleRegistry(loadedSlot.Modules.ToArray());

        // create the integrator
        IIntegrator integrator = new SemiImplicitIntegrator();

        // cache initial modules state
        var initialState = loadedSlot.State;

        // create the simulation
        simulation = new SimulationCore(moduleRegistry, integrator, initialState);

        // create the scoring manager
        scoreManager = new ScoreManager(this, simulation, loadedSlot.Score, loadedSlot.EqPoints);

        Debug.Log("Load completed!");

        SimulationStart();
    }

    
    public async void SavePlanet(string slotName = "Test_Slot")
    {
        await SaveManager.SaveAsync(planetBaker.GetHeightTexture(), 
            simulation.ModuleRegistry, simulation.CurrentState, scoreManager, 
            saveThumbnailGenerator.CaptureSaveThumbnailJpg(), slotName);

        Debug.Log("Save completed!");
    }

    [EasyButtons.Button]
    private void TestSave()
    {
        SavePlanet();
    }

    private void NextStep()
    {
        var speedMultiplier = timeController.GetSpeed();
        simulation.StepMultiple(speedMultiplier);
    }

    private void SimulationStart()
    {
        timeController.HandlePlay();
        OnSimulationStart?.Invoke();
    }

    private void CreateNewSimulation()
    {
        // initiate the modules registry
        var moduleRegistry = new ModuleRegistry(initialValues.GetModulesSO());

        // create the integrator
        IIntegrator integrator = new SemiImplicitIntegrator();

        // cache initial modules state
        var initialState = new SystemState(initialValues.GetInitialValues(), time: 0.0, dt: 0.002f, step: 0);

        // create the simulation
        simulation = new SimulationCore(moduleRegistry, integrator, initialState);

        // create the scoring manager
        scoreManager = new ScoreManager(this, simulation);

        if (isRandom)
            planetBaker.seed = UnityEngine.Random.Range(int.MinValue, int.MaxValue);

        planetBaker.OnBakeCompleted += SimulationStart;
    }

    [EasyButtons.Button]
    private void ApplyImpulse()
    {
        ApplyImpulse(applyImpulseOverrideIndex);
    }

    [EasyButtons.Button]
    private void AddEQPoints()
    {
        ScoreManager.AddEqPoints();
    }
}