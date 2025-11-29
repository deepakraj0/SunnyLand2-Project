using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class PlayerController : MonoBehaviour
{
    //Start variables
    private Rigidbody2D rb;
    //[SerializeField] private Animator anim;     //if we want the variable to be accessible via unity but still make it private
    private Animator anim;
    private Collider2D coll;
    

    //Finite State Machine
    private enum State { idle, running, jumping, falling, hurt, climb}
    private State state = State.idle;

    //Ladder Variables
    [HideInInspector]public bool canClimb = false;
    [HideInInspector] public bool bottomLadder = false;
    [HideInInspector] public bool topLadder = false;
    public ladder ladder1;
    private float naturalGravity = 2f;
    [SerializeField] float climbSpeed = 3f;

    //Inspector variables
    [SerializeField] private LayerMask ground;
    [SerializeField] private float speed = 5f;
    [SerializeField] private float jumpForce = 10f;
    //[SerializeField] private int cherries = 0;
    //[SerializeField] private int coins = 0;
    //[SerializeField] private TextMeshProUGUI cherryText;
    //[SerializeField] private TextMeshProUGUI coinText;
    [SerializeField] private float hurtForce = 10f;
    [SerializeField] private AudioSource cherry;
    [SerializeField] private AudioSource coin;
    [SerializeField] private AudioSource gem;
    [SerializeField] private AudioSource footstep;
    [SerializeField] private AudioSource hurtaud;
    //[SerializeField] private int health;
    //[SerializeField] private TextMeshProUGUI healthAmount;

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        coll = GetComponent<Collider2D>();
        PermanentUI.perm.healthAmount.text = PermanentUI.perm.health.ToString();
        naturalGravity = rb.gravityScale;
    }
    private void Update()
    {
        if (state == State.climb)
        {
            Climb();
        }
        else if (state != State.hurt)
        {
            Movement();
        }
        AnimationState();
        anim.SetInteger("state", (int)state);   //sets Animation based on Enumerator states
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
       if(collision.tag == "Collectible")
        {
            cherry.Play();
            Destroy(collision.gameObject);
            if (PermanentUI.perm.health < 5)
            {
                PermanentUI.perm.health += 1;
            }
            PermanentUI.perm.healthAmount.text = PermanentUI.perm.health.ToString();
        }
        if (collision.tag == "Currency")
        {
            coin.Play();
            Destroy(collision.gameObject);
            PermanentUI.perm.coins += 1;
            PermanentUI.perm.coinText.text = PermanentUI.perm.coins.ToString();
        }
        if (collision.tag == "PowerUp")
        {
            gem.Play();
            Destroy(collision.gameObject);
            jumpForce = 20f; speed = 10;
            GetComponent<SpriteRenderer>().color = Color.yellow;
            StartCoroutine(ResetPower());
        }
        if(collision.tag == "HurtObj")
        {
            hurtaud.Play();
            state = State.hurt;
            HandleHealth();
            if (collision.gameObject.transform.position.x > transform.position.x)
            {
                //Enemy is to the right and therfore the player should be damaged and move left
                rb.velocity = new Vector2(-hurtForce, rb.velocity.y);
            }
            else
            {
                //Enemy is to the left and therfore the player should be damaged and move right
                rb.velocity = new Vector2(hurtForce, rb.velocity.y);
            }
        }
        if (collision.tag == "Poison")
        {
            hurtaud.Play();
            Destroy(collision.gameObject);
            GetComponent<SpriteRenderer>().color = Color.green;
            for (int i = 0; i < 3; i++)
            {
                HandleHealth();
            }
            StartCoroutine(ResetNormalcy());
        }
    }

    private void OnCollisionEnter2D(Collision2D other)
    {
        if (other.gameObject.tag == "Enemy")
        {
            Enemy enemy = other.gameObject.GetComponent<Enemy>();
            if (state == State.falling)
            {
                enemy.JumpedOn();
                Jump();
            }
            else
            {
                hurtaud.Play();
                state = State.hurt;
                HandleHealth(); //Deals with health, updating UI and will reset level if health<=0
                if (other.gameObject.transform.position.x > transform.position.x)
                {
                    //Enemy is to the right and therfore the player should be damaged and move left
                    rb.velocity = new Vector2(-hurtForce, rb.velocity.y);
                }
                else
                {
                    //Enemy is to the left and therfore the player should be damaged and move right
                    rb.velocity = new Vector2(hurtForce, rb.velocity.y);
                }
            }
        }
    }

    private void HandleHealth()
    {
        PermanentUI.perm.health -= 1;
        PermanentUI.perm.healthAmount.text = PermanentUI.perm.health.ToString();
        if (PermanentUI.perm.health <= 0)
        {
            PermanentUI.perm.Reset();
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }

    private void Movement()
    {
        float hdirection = Input.GetAxis("Horizontal");
        if(canClimb && Mathf.Abs(Input.GetAxis("Vertical"))> .1f)
        {
            state = State.climb;
            rb.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
            transform.position = new Vector3(ladder1.transform.position.x, rb.position.y);
            rb.gravityScale = 0f;
        }


        //if (Input.GetKey(KeyCode.LeftArrow))                //alt method for hardcoding controls, here we use unity default controls
        if (hdirection < 0)    //moving left
        {
            rb.velocity = new Vector2(-speed, rb.velocity.y);
            transform.localScale = new Vector2(-1, 1);
            //anim.SetBool("running", true);                //currently running paramter deleted- alt way of switching between animations
        }
        //else if (Input.GetKey(KeyCode.RightArrow))
        else if (hdirection > 0)       //moving right
        {
            rb.velocity = new Vector2(speed, rb.velocity.y);
            transform.localScale = new Vector2(1, 1);
            //anim.SetBool("running", true);
        }
        /* else
         {
             //anim.SetBool("running", false);
         }*/
        //if (Input.GetKeyDown(KeyCode.Space))
        if (Input.GetButtonDown("Jump") && coll.IsTouchingLayers(ground))    //Jumping
        {
            Jump();
        }
    }
    private void Jump()
    {
        rb.velocity = new Vector2(rb.velocity.x, jumpForce);
        state = State.jumping;
    }

    private void AnimationState()
    {
        if( state == State.climb)
        {
            if (rb.velocity.y == 0)
            {
                anim.speed = 0f;
                rb.velocity = Vector2.zero;
            }
        }
        else if (state == State.jumping)
        {
            if(rb.velocity.y < .1f)
            {
                state = State.falling;
            }
        }
        else if(state == State.falling)
        {
            if (coll.IsTouchingLayers(ground))
            {
                state = State.idle;
            }
        }
        else if(state == State.hurt)
        {
            if(Mathf.Abs(rb.velocity.x) < .1f)
            {
                state = State.idle;
            }
        }
        else if (Mathf.Abs(rb.velocity.x) > 2f)
        {
            //moving
            state = State.running;
        }
        else
        {
            if (coll.IsTouchingLayers(ground))
            {
                state = State.idle;
            }
            else
            {
                state = State.falling;
            }
        }
    }
    
    private void Footstep()
    {
        footstep.Play();
    }

    private IEnumerator ResetPower()
    {
        yield return new WaitForSeconds(10);
        jumpForce = 10f;
        speed = 8f;
        GetComponent<SpriteRenderer>().color = Color.white;
    }
    private IEnumerator ResetNormalcy()
    {
        yield return new WaitForSeconds(5);
        GetComponent<SpriteRenderer>().color = Color.white;
    }
    private void Climb()
    {
        if (Input.GetButtonDown("Jump"))    //Jumping
        {
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            canClimb = false;
            rb.gravityScale = naturalGravity;
            anim.speed = 1f;
            Jump();
            return;
        }
        float vDirection = Input.GetAxis("Vertical");
        if(vDirection > .2f && !topLadder)    //Climbing up
        {
            rb.velocity = new Vector2(0f, vDirection * climbSpeed);
            anim.speed = 1f;
        }
        else if (vDirection < .2f && !bottomLadder) //Climbing down
        {
            rb.velocity = new Vector2(0f, vDirection * climbSpeed);
            anim.speed = 1f;
        }
        //else    //Still
        else if(rb.velocity.y == 0)
        {
            anim.speed = 0f;
            rb.velocity = Vector2.zero;
        }
    }
        
}
