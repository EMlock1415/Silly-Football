using System;
using System.Runtime.CompilerServices;
using Unity.VisualScripting;
using UnityEngine;

public class Player : MonoBehaviour
{
    [SerializeField] GameObject ball;
    [SerializeField] float gravity = -0.5f;
    private int GroundLayer = 6;
    private float playerHeight = 0.4f;
    private float playerWidth = 0.2f;
    private bool isGrounded;
    private float fallSpeed;
    private Ray downRay;
    private void Start()
    {

    }
    private void Update()
    {
        RunTowardsBall();
        Gravity();
    }
    private void RunTowardsBall()
    {
        transform.forward = new Vector3(ball.transform.position.x - transform.position.x,0,ball.transform.position.z - transform.position.z);
        transform.position = transform.position + transform.forward*Time.deltaTime;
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
    private void OnDrawGizmos()
    {
        Gizmos.DrawLine(transform.position,transform.position-transform.up*playerHeight/2);
    }
}
