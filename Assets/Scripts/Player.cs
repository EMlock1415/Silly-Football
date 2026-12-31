using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

public class Player : MonoBehaviour
{
    [SerializeField] private Ball ball;
    [SerializeField] private Transform footPosition;
    [SerializeField] private float playerSpeed = 0.2f;
    [SerializeField] private float gravity = -0.5f;
    [SerializeField] private float debugKickStrength;
    [SerializeField] public int playerTeam;
    [SerializeField] private Transform basePosition;
    [SerializeField] private GameObject teamGoal;
    [SerializeField] private GameObject enemyGoal;
    [SerializeField] private Transform dummy;
    [SerializeField] private TextMeshPro debugText;
    private float pitchLength = 7;
    private float pitchWidth = 5;
    private int GroundLayer = 6;
    private float playerHeight = 0.4f;
    private float playerWidth = 0.2f;
    private bool isGrounded;
    private float fallSpeed;
    private Ray downRay;
    private InputAction jumpAction;
    private float kickCD = 1f;
    private float dribbleCD = 0.2f;
    private List<Player> players = new List<Player>();
    private List<Player> teamPlayers = new List<Player>();
    private List<Player> enemyPlayers = new List<Player>();
    private List<Action> actionList = new List<Action>();
    private Vector3 targetPos;
    private bool canKick;
    private bool canDribble;
    public Transform closestEnemyPlayer;
    public Transform closestTeamPlayer;
    private Vector3 bestBallCarrySpot;
    private Transform passingTarget;
    private enum GameStates
    {
        idle,
        ihaveball,
        teamhasball,
        enemyhasball,
        transition,
    }
    private GameStates gameStates;
    private Dictionary<Action,float> onBallActionUtility = new Dictionary<Action, float>();
    private Dictionary<Action,float> offBallActionUtilityT = new Dictionary<Action, float>();
    private Dictionary<Action,float> offBallActionUtilityE = new Dictionary<Action, float>();
    private List<Vector3> ballCarrySpots;
    
    private void Start()
    {
        jumpAction = InputSystem.actions.FindAction("Jump");
        players = FindObjectsByType<Player>().ToList();
        ball = FindAnyObjectByType<Ball>();
        Debug.Log(players.Count());
        foreach (Player player in players)
        {
            
            if (player.playerTeam == playerTeam)
            {
                teamPlayers.Add(player);
            }
            if (player.playerTeam != playerTeam)
            {
                enemyPlayers.Add(player);
            }
        }
        InitialiseEnemyHasBall();
        InitialiseOnBallActionUtilityTable();
        
        List<Goal> goals = FindObjectsByType<Goal>().ToList();
        foreach (Goal goal in goals)
        {
            if(goal.teamGoal == playerTeam)
            {
                teamGoal = goal.gameObject;   
            }
            else
            {
                enemyGoal = goal.gameObject;
            }
        }
        
    }
    private void Update()
    {
        if (kickCD >= 0f)
        {
            kickCD -= Time.deltaTime;
        }
        closestEnemyPlayer = GetClosestEnemyPlayer().transform;
        ResolveMovement();
        Gravity();
        if (jumpAction.WasPressedThisFrame())
        {
            Jump();
        }
        if (kickCD <= 0f)
        {
            canKick = true;
        }
        
        
        switch (gameStates)
        {
            case GameStates.idle:
            break;
            case GameStates.ihaveball:
            DecideOnBallPositionTarget();
            UpdateOnBallActionUtilityScores();
            UpdateDebugTextOnBall();
            if (GetClosestPlayerToBall() != GetComponent<Player>())
            {
                Player a = GetClosestPlayerToBall();
                if (enemyPlayers.Contains(a))
                {
                    InitialiseEnemyHasBall();
                }
                if (teamPlayers.Contains(a))
                {
                    InitialiseTeamHasBall();
                }
            }
            if (Vector3.Magnitude(footPosition.position - ball.transform.position) <= playerWidth  && canKick) // condition for canKick?
            {
                HighestUtilityActionOnBall().Invoke();
            }
            break;
            case GameStates.teamhasball:
            
            UpdateOffBallActionUtilityScoresT();
            HighestUtilityActionOffBallT().Invoke();

            if (GetClosestPlayerToBall() == GetComponent<Player>())
            {
                InitialiseIHaveBall();
            }
            if (enemyPlayers.Contains(GetClosestPlayerToBall()))
            {
                InitialiseEnemyHasBall();
            }
            break;
            case GameStates.enemyhasball:
            UpdateOffBallActionUtilityScoresE();
            HighestUtilityActionOffBallE().Invoke();
            UpdateDebugTextOffBallE();
            if (GetClosestPlayerToBall() == GetComponent<Player>())
            {
                InitialiseIHaveBall();
            }
            if (teamPlayers.Contains(GetClosestPlayerToBall()))
            {
                InitialiseTeamHasBall();
            }
            break;
            case GameStates.transition:
            break;
        }
        
    }
    private void ResolveMovement()
    {
        if (Vector3.Magnitude(ProjectDown(transform.position) - ProjectDown(targetPos)) >= playerWidth)
        {
            Vector3.Slerp(ProjectDown(transform.forward),new Vector3(targetPos.x - transform.position.x,0,targetPos.z - transform.position.z),0.1f);
            transform.forward = new Vector3(targetPos.x - transform.position.x,0,targetPos.z - transform.position.z);
            transform.position = transform.position + transform.forward*Time.deltaTime*playerSpeed;
        }
        
    }
    private void Gravity()
    {
        downRay = new Ray(transform.position,-transform.up);
        isGrounded = Physics.SphereCast(downRay,playerWidth/2,playerHeight/2-playerWidth/2);
        if (!isGrounded)
        {
            fallSpeed += gravity*Time.deltaTime;
        }
        if (isGrounded)
        {
            fallSpeed = 0f;
        }
        transform.position += new Vector3(0,fallSpeed*Time.deltaTime,0);
    }
    private void Jump()
    {
        if (isGrounded)
        {
            isGrounded = false;
            transform.position+=Vector3.up*0.1f;
            fallSpeed = 2f;
        }
    }
    private void OnDrawGizmos()
    {
        //Gizmos.DrawLine(transform.position,transform.position-transform.up*playerHeight/2);
    }

    private void NullAction()
    {
        
    }

    /*
    On Ball Actions!!!!!
    */

    /// <summary>
    /// Pass ball to target.
    /// </summary>
    private void Pass()
    {
        if (canKick)
        {
            kickCD = 1f;
            Vector3 impulseDir = ball.AngleUp(new Vector3(passingTarget.position.x,0,passingTarget.position.z) - ball.transform.position,15);
            ball.LaunchBall(impulseDir,2.5f);
        }
    }
    /// <summary>
    /// Hit ball towards goal fast. Put target shot placement spot as argument for function?
    /// </summary>
    private void Shoot()
    {
        /// Maybe look at goalie location to determine left or right side of goal?
        if (canKick)
        {
            kickCD = 1f;
            Vector3 impulseDir = ball.AngleUp(new Vector3(enemyGoal.transform.position.x,0,enemyGoal.transform.position.z) - transform.position,25);
            ball.LaunchBall(impulseDir,3.5f);
        }
    }
    /// <summary>
    /// Hit ball far
    /// </summary>
    private void Clear()
    {
        if (canKick)
        {
            kickCD = 1f;
            Vector3 impulseDir = ball.AngleUp(new Vector3(-teamGoal.transform.position.x,0,-teamGoal.transform.position.z) - transform.position,65);
            ball.LaunchBall(impulseDir,3);
        }
    }
    /// <summary>
    /// Choose best spot to carry the ball to and set that as a variable (bestBallCarrySpot),
    /// then choose to go fast or slow.
    /// </summary>
    private void BallCarry()
    {
        
    }
    private void DribbleTouch(Vector3 dribbleDir,float speed)
    {
        if (canDribble)
        {
            kickCD = 1f;
            Vector3 impulseDir = ball.AngleUp(new Vector3(dribbleDir.x,0,dribbleDir.z) - transform.position,15);
            ball.LaunchBall(impulseDir,speed);
        }
    }

    /*
    Off Ball In Possession Actions!!!!!
    */

    private void HoldPositionT()
    {
        // Calculate where you want to stand or something;
        targetPos = ProjectDown(basePosition.position);
        float widthOffset;
        float lengthOffset;

        widthOffset = ball.transform.position.z/2;
        lengthOffset = ball.transform.position.x/8;

        targetPos += new Vector3(lengthOffset,0,widthOffset);
        targetPos = new Vector3(Mathf.Clamp(targetPos.x,-pitchLength/2,pitchLength/2),0,Mathf.Clamp(targetPos.z,-pitchWidth/2,pitchWidth/2));
    }

    /*
    Off Ball Out Of Possession Actions!!!!!
    */

    /// <summary>
    /// Try to make a touch on the ball. Manager decides if it is successful?
    /// </summary>
    private void Tackle()
    {
        
    }
    /// <summary>
    /// Run towards ball
    /// </summary>
    private void PressBall()
    {
        targetPos = ProjectDown(ball.transform.position);
    }
    /// <summary>
    /// Stick close to closestEnemyPlayer
    /// </summary>
    private void MarkPlayer()
    {
        float markingTightness = 0.8f; // in [0,1]
        Vector3 markingPosition = markingTightness*closestEnemyPlayer.position + (1-markingTightness)*basePosition.position;
        targetPos = ProjectDown(markingPosition);
        
    }
    /// <summary>
    /// Set target position based on where ball is (and closest player?)
    /// </summary>
    private void HoldPositionE()
    {
        // Calculate where you want to stand or something;
        targetPos = ProjectDown(basePosition.position);
        float widthOffset;
        float lengthOffset;

        widthOffset = ball.transform.position.z/2;
        lengthOffset = ball.transform.position.x/4;

        targetPos += new Vector3(lengthOffset-(transform.position.x - teamGoal.transform.position.x)*1/3,0,widthOffset);
        targetPos =  new Vector3(Mathf.Clamp(targetPos.x,-pitchLength/2,pitchLength/2),0,Mathf.Clamp(targetPos.z,-pitchWidth/2,pitchWidth/2)*2/3);
    }

    /// <summary>
    /// Initialises the Action Utility Dictionary with actions for Keys and (weights) floats for Values. 
    /// Those floats will be calculated per action, and the highest weight action will be chosen.
    /// </summary>
    private void InitialiseOnBallActionUtilityTable()
    {
        onBallActionUtility.Clear();
        
        onBallActionUtility.Add(Clear,0);
        onBallActionUtility.Add(Shoot,0);
        onBallActionUtility.Add(BallCarry,0);
        onBallActionUtility.Add(Pass,0);
        
    }
    private void InitialiseOffBallActionUtilityTTable()
    {
        offBallActionUtilityT.Clear();

        offBallActionUtilityT.Add(HoldPositionT,0);
    }
    private void InitialiseOffBallActionUtilityETable()
    {
        offBallActionUtilityE.Clear();

        offBallActionUtilityE.Add(Tackle,0);
        offBallActionUtilityE.Add(MarkPlayer,0);
        offBallActionUtilityE.Add(PressBall,0);
        offBallActionUtilityE.Add(HoldPositionE,0);
    }
    private void UpdateShootUtility()
    {
        onBallActionUtility[Shoot] = EvalShootScore();
    }
    private void UpdatePassUtility()
    {
        onBallActionUtility[Pass] = EvalPassScore();
    }
    private void UpdateBallCarryUtility()
    {
        onBallActionUtility[BallCarry] = EvalBallCarryScore();
    }
    private void UpdateClearUtility()
    {
        onBallActionUtility[Clear] = EvalClearScore();
    }
    private void UpdateTackleUtility()
    {
        offBallActionUtilityE[Tackle] = EvalTackleScore();
    }
    private void UpdateHoldPositionEUtility()
    {
        offBallActionUtilityE[HoldPositionE] = EvalHoldPositionEScore();
    }
    private void UpdatePressBallUtility()
    {
        offBallActionUtilityE[PressBall] = EvalPressBallScore();
    }
    private void UpdateMarkPlayerUtility()
    {
        offBallActionUtilityE[MarkPlayer] = EvalMarkPlayerScore();
    }
    private void UpdateHoldPositionTUtility()
    {
        offBallActionUtilityT[HoldPositionT] = EvalHoldPositionTScore();
    }
    private void UpdateOnBallActionUtilityScores()
    {
        UpdateShootUtility();
        UpdateBallCarryUtility();
        UpdateClearUtility();
        UpdatePassUtility();
    }
    private void UpdateOffBallActionUtilityScoresT()
    {
        UpdateHoldPositionTUtility();
    }
    private void UpdateOffBallActionUtilityScoresE()
    {
        UpdateTackleUtility();
        UpdateMarkPlayerUtility();
        UpdateHoldPositionEUtility();
        UpdatePressBallUtility();
    }

    private void InitialiseIdle()
    {
        gameStates = GameStates.idle;
    }
    private void InitialiseIHaveBall()
    {
        gameStates = GameStates.ihaveball;
        Debug.Log("Initialiseing I have Balsdl");
    }
    private void InitialiseTeamHasBall()
    {
        gameStates = GameStates.teamhasball;
    }
    private void InitialiseEnemyHasBall()
    {
        gameStates = GameStates.enemyhasball;
        Debug.Log("Initialising Not Me has baLL");
    }
    private void InitialiseTransition()
    {
        gameStates = GameStates.transition;
    }
    private void DecideOnBallPositionTarget()
    {
        targetPos = ProjectDown(ball.transform.position);
    }
    
    private Player GetClosestPlayerToBall()
    {
        Player closestPlayer = GetComponent<Player>();
        foreach (Player player in players)
        {
            if (Vector3.Magnitude(player.transform.position - ball.transform.position) < Vector3.Magnitude(closestPlayer.transform.position - ball.transform.position))
            {
                closestPlayer = player;
            }
        }
        return closestPlayer;
    }
    private Player GetClosestEnemyPlayer()
    {
        Player returnPlayer = FindAnyObjectByType<Player>();
        float distance = Vector3.Magnitude(returnPlayer.transform.position - transform.position);
        foreach(Player player in enemyPlayers)
        {
            if (Vector3.Magnitude(player.transform.position - transform.position) < Vector3.Magnitude(returnPlayer.transform.position - transform.position))
            {
                returnPlayer = player;    
            }
        }
        return returnPlayer;
    }

    // Eval functions: returns float in [0,1]. components in [0,1], sum divided by sum of weights

    /// <summary>
    /// Evaluate shooting utility. To add: Angle of shot, shot placement
    /// </summary>
    /// <returns></returns>
    private float EvalShootScore()
    {
        List<float> components = new List<float>();
        List<float> weights = new List<float>();
        float totalEval = 0;

        //Distance Component
        float distanceEval = 0;
        float distanceMult = 1f;
        
        distanceEval = 1/Mathf.Pow(1+(0.5f*Vector3.Magnitude(transform.position - enemyGoal.transform.position)),1);
        
        components.Add(distanceEval);
        weights.Add(distanceMult);

        // Guys-in-front component
        float enemiesInfrontEval = 0f;
        float enemiesInfrontMult = 0.5f;
        Vector3 lineToGoal = enemyGoal.transform.position - transform.position;
        foreach (Player enemyPlayer in enemyPlayers)
        {
            Vector3 lineToEnemy = enemyPlayer.transform.position - transform.position;
            if (Vector3.Angle(lineToGoal,lineToEnemy) <= 30)
            {
                enemiesInfrontEval -= 1/Mathf.Pow(1+0.5f*Vector3.Angle(lineToGoal,lineToEnemy),1);
            }
        }
        components.Add(enemiesInfrontEval);
        weights.Add(enemiesInfrontMult);

        // sum all components and weights
        for (int i = 0; i < components.Count; i++)
        {
            totalEval += (components[i] * weights[i])/weights.Sum();;
            
        }
        return totalEval;
    }
    /// <summary>
    /// Evaluate passing utility for each teammate, then decide best passing target and return utility for that pass
    /// </summary>
    /// <returns></returns>
    private float EvalPassScore()
    {
        // add score for shooting, clearing etc of other teammates and add that to utility eval
        List<float> components = new List<float>();
        List<float> weights = new List<float>();
        float totalEval = 0;

        foreach (Player teamPlayer in teamPlayers)
        {
            if (teamPlayer != GetComponent<Player>())
            {
                float tempEval = 0;
                // Distance (medium)
                float distanceComponent = 0f;
                float distanceWeight = 0.5f;
                float distance = Vector3.Magnitude(teamPlayer.transform.position - ball.transform.position);
                distanceComponent = 1/(Mathf.Pow(distance-1,2)+1);
                components.Add(distanceComponent);
                weights.Add(distanceWeight);
                Vector3 lineToTarget = teamPlayer.transform.position - ball.transform.position;

                // Guys infront
                float enemiesInfrontEval = 0f;
                float enemiesInfrontMult = 1f;
                foreach (Player enemyPlayer in enemyPlayers)
                {
                    Vector3 lineToEnemy = enemyPlayer.transform.position - ball.transform.position;
                    if (Vector3.Angle(lineToTarget,lineToEnemy) <= 30 && Vector3.Magnitude(lineToEnemy) - Vector3.Magnitude(lineToTarget) < 0f)
                    {
                        enemiesInfrontEval -= 1/Mathf.Pow(1+0.5f*Vector3.Angle(lineToTarget,lineToEnemy),1);
                    }
                }
                components.Add(enemiesInfrontEval);
                weights.Add(enemiesInfrontMult);

                // Distance of close guys to target

                float enemiesCloseEval = 0f;
                float enemiesCloseMult = 0.3f;
                
                foreach (Player enemyPlayer in enemyPlayers)
                {
                    enemiesCloseEval += 0.05f;
                    Vector3 lineToEnemy = enemyPlayer.transform.position - teamPlayer.transform.position;
                    if (Vector3.Magnitude(lineToEnemy) <= 1.5f)
                    {
                        float teamEnemyDelta = Mathf.Abs(Vector3.Magnitude(ball.transform.position - teamPlayer.transform.position) - Vector3.Magnitude(ball.transform.position - enemyPlayer.transform.position));
                        enemiesCloseEval += -1/Mathf.Pow(1+Vector3.Magnitude(lineToEnemy),1) * 1/(Mathf.Pow(1+teamEnemyDelta,3));
                    }
                    
                }
                components.Add(enemiesCloseEval);
                weights.Add(enemiesCloseMult);

                // distance to goal differential (medium)
                float distanceToGoalEval = 0f;
                float distanceToGoalMult = 1f;

                Vector3 targetLineToGoal = ProjectDown(teamPlayer.transform.position) - ProjectDown(enemyGoal.transform.position);
                Vector3 selfLineToGoal = ProjectDown(teamPlayer.transform.position) - ProjectDown(enemyGoal.transform.position);
                float difference = Vector3.Magnitude(selfLineToGoal) - Vector3.Magnitude(targetLineToGoal);
                distanceToGoalEval = 2*Mathf.Pow(difference/pitchLength,1);
                components.Add(distanceToGoalEval);
                weights.Add(distanceToGoalMult);

                // angle from forward direction
                float angleEval = 0f;
                float angleWeight = 0.5f;
                if (Vector3.Angle(lineToTarget,transform.forward) <= 60)
                {
                    angleEval = 0.1f;
                }
                components.Add(angleEval);
                weights.Add(angleWeight);

                // sum all components and weights
                for (int i = 0; i < components.Count; i++)
                {
                    tempEval += (components[i] * weights[i])/weights.Sum();
                }
                tempEval += Random.Range(0f,0.15f); // (replace with positive utility for passing based on position)
                if (tempEval >= totalEval)
                {
                    totalEval = tempEval;
                    passingTarget = teamPlayer.transform;
                }
            }
        }
        
        return totalEval;
    }

    /// <summary>
    /// Evaluate ball carry utility for each teammate, then decide best ball carry target/destination and return utility for that
    /// </summary>
    /// <returns></returns>
    private float EvalBallCarryScore()
    {
        // PickDestination™()
        // Update dribbleTarget
        // Eval function for said target
        // ReturnThat();
        return 0;
    }

    /// <summary>
    /// Evaluate clearing utility.
    /// </summary>
    /// <returns></returns>
    private float EvalClearScore()
    {
        List<float> components = new List<float>();
        List<float> weights = new List<float>();
        float totalEval = 0;

        // distance-from-goal component
        float distanceComponent = 0f;
        float distanceWeight = 1f;
        float distanceToOwnGoal = Vector3.Magnitude(ball.transform.position - teamGoal.transform.position); 
        distanceComponent = 1/Mathf.Pow((1+distanceToOwnGoal),3f);
        components.Add(distanceComponent);
        weights.Add(distanceWeight);

        // enemy-distances component
        float enemyProximityComponent = 0;
        float enemyProximityWeight = 0.5f;
        foreach (Player enemy in enemyPlayers)
        {
            float distance = Vector3.Magnitude(enemy.transform.position - ball.transform.position);
            if (distance <= 2f)
            {
                enemyProximityComponent += 1/Mathf.Pow((1+distance),3) - 0.2f;
            }
        }
        components.Add(enemyProximityComponent);
        weights.Add(enemyProximityWeight); 

        // Adding up
        for (int i = 0; i < components.Count; i++)
        {
            totalEval += (components[i] * weights[i])/weights.Sum();;
        }
        return totalEval;
    }

    /*
    In possession utility evaluation
    */

    private float EvalHoldPositionTScore()
    {
        return 1;
    }

    /*
    Out of possession utility evaluation
    */

    private float EvalTackleScore()
    {
        List<float> components = new List<float>();
        List<float> weights = new List<float>();
        float totalEval = 0;

        return totalEval;
    }
    private float EvalHoldPositionEScore()
    {
        List<float> components = new List<float>();
        List<float> weights = new List<float>();
        float totalEval = 0.5f;
        return totalEval;
    }
    private float EvalMarkPlayerScore()
    {
        List<float> components = new List<float>();
        List<float> weights = new List<float>();
        float totalEval = 0;
        Transform closestMarkingPlayer = closestEnemyPlayer.GetComponent<Player>().closestEnemyPlayer;

        // distrance of enemie plasyer component!!1!
        float distanceEval = 0f;
        float distanceWeight = 1f;
        float distance = Vector3.Magnitude(closestEnemyPlayer.position - transform.position);
        distanceEval = 1/MathF.Pow(1+0.5f*distance,1);
        components.Add(distanceEval);
        weights.Add(distanceWeight);

        // distance to basePosition

        float distanceEval2 = 0f;
        float distanceWeight2 = 1f;
        distance = Vector3.Magnitude(transform.position - basePosition.position);
        distanceEval2 = -0.5f*Mathf.Sqrt(distance);
        components.Add(distanceEval2);
        weights.Add(distanceWeight2);

        // likelihood ofgetting a pass?

        float passchanceEval = 0f;
        float passchanceWeight = 1f;
        if (closestMarkingPlayer == transform)
        {
            passchanceEval = 1/Mathf.Pow(1+Vector3.Magnitude(ProjectDown(transform.position) - ProjectDown(closestMarkingPlayer.position)),1);
        }
        else
        {
            passchanceEval = 1/Mathf.Pow(1+Vector3.Magnitude(ProjectDown(transform.position) - ProjectDown(closestMarkingPlayer.position)),2);
        }
        components.Add(passchanceEval);
        weights.Add(passchanceWeight);

        // sum all components and weights
        for (int i = 0; i < components.Count; i++)
        {
            totalEval += (components[i] * weights[i])/weights.Sum();;
        }
        return totalEval;
    }
    private float EvalPressBallScore()
    {
        List<float> components = new List<float>();
        List<float> weights = new List<float>();
        float totalEval = 0;
        float distanceToBall = Vector3.Magnitude(ProjectDown(transform.position) - ProjectDown(ball.transform.position));
        bool isClosestToBall = true;
        foreach (Player player in teamPlayers)
        {
            if (player != GetComponent<Player>())
            {
                float playerDistanceToBall = Vector3.Magnitude(ProjectDown(player.transform.position) - ProjectDown(ball.transform.position));
                if (playerDistanceToBall < distanceToBall)
                {
                    isClosestToBall = false;
                }
            }
        }

        // are you the closest player?
        float closestPlayerEval = 0;
        float closestPlayerWeight = 1f;
        if (isClosestToBall)
        {
            closestPlayerEval = 1f;
        }
        else
        {
            closestPlayerEval = 0f;
        }
        components.Add(closestPlayerEval);
        weights.Add(closestPlayerWeight);

        // distance
        float distanceEval = 0f;
        float distanceMult = 1f;

        distanceEval = 1/Mathf.Pow((1+distanceToBall),1);
        components.Add(distanceEval);
        weights.Add(distanceMult);

        // sum all components and weights
        for (int i = 0; i < components.Count; i++)
        {
            totalEval += (components[i] * weights[i])/weights.Sum();;
        }
        return totalEval;
    }

    private Action HighestUtilityActionOnBall()
    {
        float returnActionWeight = 0;
        Action returnAction = NullAction;
        foreach (Action action in onBallActionUtility.Keys)
        {
            float tempWeight = onBallActionUtility[action];
            if (tempWeight > returnActionWeight)
            {
                returnActionWeight = tempWeight;
                returnAction = action;
            }
        }
        return returnAction;
    }
    private Action HighestUtilityActionOffBallT()
    {
        float returnActionWeight = 0;
        Action returnAction = NullAction;
        foreach (Action action in offBallActionUtilityT.Keys)
        {
            float tempWeight = offBallActionUtilityT[action];
            if (tempWeight > returnActionWeight)
            {
                returnActionWeight = tempWeight;
                returnAction = action;
            }
        }
        return returnAction;
    }
    private Action HighestUtilityActionOffBallE()
    {
        float returnActionWeight = 0;
        Action returnAction = NullAction;
        foreach (Action action in offBallActionUtilityE.Keys)
        {
            float tempWeight = offBallActionUtilityE[action];
            if (tempWeight > returnActionWeight)
            {
                returnActionWeight = tempWeight;
                returnAction = action;
            }
        }
        return returnAction;
    }
    private void UpdateDebugTextOnBall()
    {
        debugText.text = "";
        string temp = "";
        foreach(Action action in onBallActionUtility.Keys)
        {
            temp += $"\nAction:  {action.Method.ToString()} \n Score: {onBallActionUtility[action].ToString()}";
        }
        debugText.text = temp;
    }
    private void UpdateDebugTextOffBallT()
    {
        debugText.text = "";
        string temp = "";
        foreach(Action action in offBallActionUtilityT.Keys)
        {
            temp += $"\nAction:  {action.Method.ToString()} \n Score: {offBallActionUtilityT[action].ToString()}";
        }
        debugText.text = temp;
    }
    private void UpdateDebugTextOffBallE()
    {
        debugText.text = "";
        string temp = "";
        foreach(Action action in offBallActionUtilityE.Keys)
        {
            temp += $"\nAction:  {action.Method.ToString()} \n Score: {offBallActionUtilityE[action].ToString()}";
        }
        debugText.text = temp;
    }
    private Vector3 ProjectDown(Vector3 vector)
    {
        return new Vector3(vector.x,0,vector.z);
    }
    private Vector3 BallPosInFuture()
    {
        return ball.transform.position;
    }
    

}
