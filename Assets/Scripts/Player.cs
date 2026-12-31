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
    [SerializeField] private Transform offBallTeamPosition;
    [SerializeField] private GameObject teamGoal;
    [SerializeField] private GameObject enemyGoal;
    [SerializeField] private Transform dummy;
    [SerializeField] private TextMeshPro debugText;
    private float pitchLength = 5;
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
            UpdateDebugText();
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
                HighestUtilityAction().Invoke();
            }
            break;
            case GameStates.teamhasball:
            DecideOffBallTeamPositionTarget();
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
            DecideOffBallEnemyPositionTarget();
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
    /// <summary>
    /// Pass ball to target.
    /// </summary>
    /// <param name="targetDir"></param>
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
    /// Pass ball to position
    /// </summary>
    /// <param name="targetDir"></param>
    private void PassToSpace(Vector3 targetDir)
    {
        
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
            ball.LaunchBall(impulseDir,4);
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
            ball.LaunchBall(impulseDir,4);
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
    private void UpdateOnBallActionUtilityScores()
    {
        UpdateShootUtility();
        UpdateBallCarryUtility();
        UpdateClearUtility();
        UpdatePassUtility();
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

    private void DecideOffBallEnemyPositionTarget()
    {
        // Calculate where you want to stand or something;
        targetPos = ProjectDown(offBallTeamPosition.position);
        float widthOffset;
        float lengthOffset;

        widthOffset = ball.transform.position.z/2;
        lengthOffset = ball.transform.position.x/4;

        targetPos += new Vector3(lengthOffset-(transform.position.x - teamGoal.transform.position.x)*1/3,0,widthOffset*2/3);
        targetPos =  new Vector3(Mathf.Clamp(targetPos.x,-5,5),0,Mathf.Clamp(targetPos.z,-4,4));
    }
    private void DecideOffBallTeamPositionTarget()
    {
        // Calculate where you want to stand or something;
        targetPos = ProjectDown(offBallTeamPosition.position);
        float widthOffset;
        float lengthOffset;

        widthOffset = ball.transform.position.z/2;
        lengthOffset = ball.transform.position.x/8;

        
        targetPos += new Vector3(lengthOffset,0,widthOffset);
        targetPos =  new Vector3(Mathf.Clamp(targetPos.x,-5,5),0,Mathf.Clamp(targetPos.z,-4,4));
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
                enemiesInfrontEval -= 1/Mathf.Pow(1+Vector3.Angle(lineToGoal,lineToEnemy),1);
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

                // Guys infront
                float enemiesInfrontEval = 0f;
                float enemiesInfrontMult = 1f;
                Vector3 lineToTarget = teamPlayer.transform.position - ball.transform.position;
                foreach (Player enemyPlayer in enemyPlayers)
                {
                    Vector3 lineToEnemy = enemyPlayer.transform.position - ball.transform.position;
                    if (Vector3.Angle(lineToTarget,lineToEnemy) <= 30 && Vector3.Magnitude(lineToEnemy) - Vector3.Magnitude(lineToTarget) < 0f)
                    {
                        enemiesInfrontEval -= 1/Mathf.Pow(1+Vector3.Angle(lineToTarget,lineToEnemy),1);
                    }
                }
                Debug.Log($"enemiesInfrontEval: {enemiesInfrontEval}");
                components.Add(enemiesInfrontEval);
                weights.Add(enemiesInfrontMult);

                // Distance of close guys to target

                float enemiesCloseEval = 0f;
                float enemiesCloseMult = 0.3f;
                
                foreach (Player enemyPlayer in enemyPlayers)
                {
                    
                    Vector3 lineToEnemy = enemyPlayer.transform.position - teamPlayer.transform.position;
                    if (Vector3.Magnitude(lineToEnemy) <= 1.5f)
                    {
                        float teamEnemyDelta = Mathf.Abs(Vector3.Magnitude(ball.transform.position - teamPlayer.transform.position) - Vector3.Magnitude(ball.transform.position - enemyPlayer.transform.position));
                        enemiesCloseEval -= 1/Mathf.Pow(1+Vector3.Magnitude(lineToEnemy),1) * 1/(Mathf.Pow(1+teamEnemyDelta,3));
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
                enemyProximityComponent += 1/Mathf.Pow((1+distance),3);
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
    private Action HighestUtilityAction()
    {
        float returnActionWeight = 0;
        Action returnAction = Pass;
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
    
    
    private void UpdateDebugText()
    {
        debugText.text = "";
        string temp = "";
        foreach(Action action in onBallActionUtility.Keys)
        {
            temp += $"\nAction:  {action.Method.ToString()} \n Score: {onBallActionUtility[action].ToString()}";
        }
        debugText.text = temp;
    }
    private Vector3 ProjectDown(Vector3 vector)
    {
        return new Vector3(vector.x,0,vector.z);
    }
    

}
