using UnityEngine;
using UnityEngine.InputSystem;
using System;
using System.Collections.Generic;
using NUnit.Framework.Constraints;
using System.Runtime.CompilerServices;
using Unity.VisualScripting.ReorderableList.Element_Adder_Menu;
using Unity.Mathematics;
using UnityEngine.Analytics;

public class Ball : MonoBehaviour
{
    [SerializeField] private float gravity = -0.5f;
    [SerializeField] private float drag = 0.5f;
    [SerializeField] private float groundDrag = 1.5f;
    [SerializeField] private float bounceStrength = 0.5f;
    
    private Vector3 oldPos;
    private Vector3 velocityCheck;
    private Vector3 velocity;
    private Ray downRay;
    private bool isGrounded;
    private float ballRadius = 0.03f;
    private float xSpeed;
    private float ySpeed;
    private float zSpeed;
    private Rigidbody rb;
    private float groundCheckCD;

    private InputAction launchAction;
    private InputAction debugAction;

    
    
    private void Start()
    {
        launchAction = InputSystem.actions.FindAction("Launch");
        debugAction = InputSystem.actions.FindAction("DebugKey");
        rb = GetComponent<Rigidbody>();
        groundCheckCD = 0f;
    }


    private void Update()
    {
        GetVelocity();
        Gravity();
    

        velocity = new Vector3(xSpeed,ySpeed,zSpeed);
        DragCalculation();
        transform.position += velocity*Time.deltaTime;

        Vector3 a = Vector3.forward;
        
    }
    private void OnCollisionEnter(Collision other)
    {
        ///
        /// Calculate bounce angle using normal
        /// 
        if (Vector3.Magnitude(velocityCheck) >= 0.4f)
        {
            
            Vector3 temp = Vector3.Reflect(velocity,other.contacts[0].normal);
            float bounceSpeed = bounceStrength * Vector3.Magnitude(velocity);
            LaunchBall(temp,bounceSpeed);
            
        }
        
    }

    private void Gravity()
    {
        downRay = new Ray(transform.position,Vector3.down);
        if (groundCheckCD >= 0f)
        {
            groundCheckCD -= Time.deltaTime;
        }
        if (groundCheckCD <= 0f)
        {
            isGrounded = Physics.SphereCast(downRay,ballRadius, ballRadius);
        }
        if (!isGrounded)
        {
            ySpeed += gravity*Time.deltaTime;
        }
        if (isGrounded)
        {
            ySpeed = 0f;
        }
        if (transform.position.y < 0)
        {
            transform.position = new Vector3(transform.position.x,0.1f,transform.position.z);
        }
    }
    private void GetVelocity()
    {
        velocityCheck = (transform.position - oldPos)/Time.deltaTime;
        oldPos = transform.position;
    }
    public void LaunchBall(Vector3 direction,float strength)
    {
        Vector3 normalisedDir = Vector3.Normalize(direction);
        Vector3 impulse = CheckInfront(normalisedDir)*strength;
        groundCheckCD = 0.1f;
        isGrounded = false;
        //transform.position += new Vector3(0,0.001f,0);
        Vector3 a = impulse;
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
            xSpeed -= xSpeed*groundDrag*Time.deltaTime;
            zSpeed -= zSpeed*groundDrag*Time.deltaTime;
        }
    }
    private Vector3 CheckInfront(Vector3 impulse)
    {
        Vector3 impulseDir = Vector3.Normalize(impulse);
        Ray ray = new Ray(transform.position,impulseDir);
        bool sphereCast = Physics.SphereCast(ray,ballRadius,out RaycastHit hitInfo,ballRadius*5);

        if (sphereCast)
        {
            Debug.Log($"We have an obstacle: {hitInfo}");
            Vector3 newReturnVector = impulse*0.05f;
            return newReturnVector;
        }
        else
        {
            return impulse;
        }
    }

    /// <summary>
    /// Returns a vector3 increasing the height of an impulse
    /// </summary>
    /// <param name="v"></param>
    /// <param name="angle"></param>
    /// <returns></returns>
    
    public Vector3 AngleUp(Vector3 v, float angle)
    {
        /// R_y^+ * R_x * R_y^-
        /// 
        /// 
        float angleDiff = Mathf.PI / 180 * Vector3.SignedAngle(Vector3.forward,v,Vector3.up);
        float a = -Mathf.PI / 180 * angle;
        var temp = MultiplyMatrices(Ry(angleDiff),Rx(a));
        var b = MultiplyMatrices(temp,Ry(-angleDiff));

        var resultMat = MultiplyMatrices(b,TransposeVector3(v));
        float x = resultMat[0][0];
        float y = resultMat[1][0];
        float z = resultMat[2][0];


        v = new Vector3(x,y,z);
        return v;
    }
    /// <summary>
    /// 
    /// </summary>
    /// <param name="theta"></param>
    /// <returns></returns>

    private List<List<float>> Ry(float theta)
    {
        float c = Mathf.Cos(theta);
        float s = Mathf.Sin(theta);
        return new List<List<float>>(){new List<float>(){c,0,s},new List<float>(){0,1,0},new List<float>(){-s,0,c}};
    }
    /// <summary>
    /// 
    /// </summary>
    /// <param name="theta"></param>
    /// <returns></returns>
    private List<List<float>> Rx(float theta)
    {
        float c = Mathf.Cos(theta);
        float s = Mathf.Sin(theta);
        return new List<List<float>>(){new List<float>(){1,0,0},new List<float>(){0,c,-s},new List<float>(){0,s,c}};
    }
    /// <summary>
    /// 
    /// </summary>
    /// <param name="theta"></param>
    /// <returns></returns>
    private List<List<float>> Rz(float theta)
    {
        float c = Mathf.Cos(theta);
        float s = Mathf.Sin(theta);
        return new List<List<float>>(){new List<float>(){c,-s,0},new List<float>(){s,c,0},new List<float>(){0,0,1}};
    }
    /// <summary>
    /// 
    /// </summary>
    /// <returns></returns>
    private List<List<float>> TestMat()
    {
        
        return new List<List<float>>(){new List<float>(){0,1,0},new List<float>(){1,0,0},new List<float>(){0,0,1}};
    }
    /// <summary>
    /// Multiplies two matrices M1 and M2
    /// </summary>
    /// <param name="M1"></param>
    /// <param name="M2"></param>
    /// <returns></returns>
    private List<List<float>> MultiplyMatrices(List<List<float>> M1,List<List<float>> M2)
    {
        if (M1[0].Count != M2.Count) return null;

        List<List<float>> returnMatrix = new List<List<float>>(){new List<float>(){1,0,0}, new List<float>(){0,1,0}, new List<float>(){0,0,1}};

        for(int j= 0; j < M1.Count; j++)
        {
            for (int k = 0; k < M2[0].Count; k++)
            {
                float temp = 0;
                for (int i = 0; i < M1[j].Count; i++)
                {
                    temp += M1[j][i] * M2[i][k];
                }
                returnMatrix[j][k] = temp;
            }
                
        }
        return returnMatrix;
    }
    /// <summary>
    /// Transposes a vector v
    /// </summary>
    /// <param name="v"></param>
    /// <returns></returns>
    private List<List<float>> TransposeVector3(Vector3 v)
    {
        List<List<float>> returnVector = new List<List<float>>(){ new List<float>(){v[0]}, new List<float>(){v[1]}, new List<float>(){v[2]} };
        return returnVector;
    }


    /// <summary>
    /// Converts spherical coordinates to cartesian. Not sure when I will use this or if it even works.
    /// phi in [0,pi), theta in [0,2pi).
    /// </summary>
    /// <param name="phi"></param>
    /// <param name="theta"></param>
    /// <returns></returns>
    private Vector3 SphericalToCartesian(float phi, float theta) // 
    {
        return new Vector3(Mathf.Sin(phi)*Mathf.Cos(theta),Mathf.Sin(phi)*Mathf.Sin(theta),Mathf.Cos(phi));

    }
    
}

