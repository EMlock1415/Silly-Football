using UnityEngine;
using UnityEngine.InputSystem;

public class Ball : MonoBehaviour
{
    [SerializeField] private float gravity = -0.5f;
    [SerializeField] private float drag = 0.5f;
    private Vector3 oldPos;
    private Vector3 velocityCheck;
    private Vector3 velocity;
    private Ray downRay;
    private bool isGrounded;
    private float ballRadius = 0.03f;
    private float xSpeed;
    private float ySpeed;
    private float zSpeed;

    private InputAction launchAction;
    private void Start()
    {
        launchAction = InputSystem.actions.FindAction("Launch");
    }


    private void Update()
    {
        GetVelocity();
        Gravity();
        if (launchAction.WasPressedThisFrame())
        {
            LaunchBall();
        }

        Debug.Log(ySpeed);
        velocity = new Vector3(xSpeed,ySpeed,zSpeed);
        DragCalculation();
        transform.position += velocity*Time.deltaTime;
        
        
    }
    private void Gravity()
    {
        downRay = new Ray(transform.position,Vector3.down);
        isGrounded = Physics.SphereCast(downRay,ballRadius, ballRadius/2);
        if (!isGrounded)
        {
            ySpeed += gravity*Time.deltaTime;
        }
        if (isGrounded)
        {
            ySpeed = 0f;
        }
    }
    private void GetVelocity()
    {
        velocityCheck = (transform.position - oldPos)*Time.deltaTime;
        oldPos = transform.position;
    }
    public void LaunchBall()
    {
        Debug.Log("Launch");
        transform.position += new Vector3(0,0.02f,0);
        Vector3 a = SphericalToCartesian(65,45);
        xSpeed = a.x;
        ySpeed = a.y;
        zSpeed = a.z;
    }
    private void DragCalculation()
    {
        if (!isGrounded)
        {
            xSpeed -= xSpeed*drag*Time.deltaTime;
            ySpeed -= ySpeed*drag*Time.deltaTime;
            zSpeed -= zSpeed*drag*Time.deltaTime;
        }
        if (isGrounded)
        {
            xSpeed -= xSpeed*drag*Time.deltaTime;
            zSpeed -= zSpeed*drag*Time.deltaTime;
        }
        
    }




    private Vector3 SphericalToCartesian(float phi, float theta) // phi in [0,pi), theta in [0,2pi)
    {
        return new Vector3(Mathf.Sin(phi)*Mathf.Cos(theta),Mathf.Sin(phi)*Mathf.Sin(theta),Mathf.Cos(phi));

    }
}

