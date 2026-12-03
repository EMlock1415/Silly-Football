using System;
using System.Runtime.CompilerServices;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class Player : MonoBehaviour
{
    [SerializeField] Ball ball;
    [SerializeField] Transform footPosition;
    [SerializeField] float playerSpeed = 0.2f;
    [SerializeField] float gravity = -0.5f;
    private int GroundLayer = 6;
    private float playerHeight = 0.4f;
    private float playerWidth = 0.2f;
    private bool isGrounded;
    private float fallSpeed;
    private Ray downRay;

    private InputAction jumpAction;
    private void Start()
    {
        jumpAction = InputSystem.actions.FindAction("Jump");
    }
    private void Update()
    {
        RunTowardsBall();
        Gravity();
        if (jumpAction.WasPressedThisFrame())
        {
            Jump();
            Debug.Log("Jump");
        }
        if (Vector3.Magnitude(footPosition.position - ball.transform.position) <= playerWidth)
        {
            ball.LaunchBall();
        }
    }
    private void RunTowardsBall()
    {
        transform.forward = new Vector3(ball.transform.position.x - transform.position.x,0,ball.transform.position.z - transform.position.z);
        transform.position = transform.position + transform.forward*Time.deltaTime*playerSpeed;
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
        Gizmos.DrawLine(transform.position,transform.position-transform.up*playerHeight/2);
    }
}
