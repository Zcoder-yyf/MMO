using System;
using JKFrame;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// 玩家客户端表现与输入适配：区分本机和远端玩家，仅由拥有者采集并发送操作意图。
/// </summary>
public class PlayerClientController : CharacterClientControllerBase<PlayerController>, IPlayerClientController
{
    public Transform cameraLookTarget { get; private set; }

    public Transform cameraFollowTarget { get; private set; }

    public Transform floatInfoPoint { get; private set; }

    private PlayerFloatInfo floatInfo;
    public bool canControl;

    #region 引用初始化、生成与头顶信息

    public override void FirstInit() //第一次被添加组建的时候调用
    {
        base.FirstInit();
        cameraLookTarget = transform.Find("CameraLookAt");
        cameraFollowTarget = transform.Find("CameraFollow");
        floatInfoPoint = transform.Find("FloatPoint");
    }

    public override void Init()
    {
        currentSkillConfig = null;
        // 对象池再次启用时清理上次玩家留下的输入缓存，由PlayerManager随后恢复控制权限。
        lastInputDir = Vector3.zero;
        lastAttackInput = false;
        canControl = false;
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        if (mainController.IsOwner) //本地玩家看不到自己名字
        {
            if (floatInfo != null)
                floatInfo.gameObject.SetActive(false);
        }
        else
        {
            if (floatInfo == null)
                floatInfo = ResSystem.InstantiateGameObject<PlayerFloatInfo>(floatInfoPoint, "PlayerFloatInfo");
            floatInfo.gameObject.SetActive(true);
            floatInfo.UpdateName(mainController.playerName.Value.ToString());
        }

        OnHpChanged(0, mainController.currentHp.Value);
    }

    #endregion

    #region 脚步与血量表现

    private void View_footStepAction()
    {
        AudioClip audioClip = ClientGlobal.Instance.Config.playerFootStepAudios[Random.Range(0, ClientGlobal.Instance.Config.playerFootStepAudios.Length)];
        AudioSystem.PlayOneShot(audioClip, transform.position);
    }

    protected override void OnFootStep()
    {
        if (ClientGlobal.Instance.Config != null)
            PlayFootStep(ClientGlobal.Instance.Config.playerFootStepAudios);
    }

    protected override void OnHpChanged(float previousValue, float newValue)
    {
        float fillAmount = ClientGlobal.Instance.Config.playerMaxHp > 0f ? Mathf.Clamp01(newValue / ClientGlobal.Instance.Config.playerMaxHp) : 0f;
        if (mainController.IsOwner)
        {
            UISystem.Show<UI_PlayerInfoWindow>().UpdateHp(fillAmount);
        }
        else if (floatInfo != null)
        {
            floatInfo.UpdateHp(fillAmount);
        }
    }

    #endregion

    #region 输入

    private void Update()
    {
        // 远端副本只呈现同步结果，不从这台客户端发送移动、跳跃或攻击请求。
        if (mainController == null || !mainController.IsSpawned || !mainController.IsOwner)
            return;
        switch (mainController.currentState.Value)
        {
            case PlayerState.Idle:
            case PlayerState.Move:
                UpdateMoveInput();
                UpdateJumpInput();
                UpdateAttackInput();
                break;
            case PlayerState.Jump:
                UpdateMoveInput();
                break;
            case PlayerState.AirDown:
                UpdateMoveInput();
                UpdateAttackInput();
                break;
            case PlayerState.Attack:
                UpdateMoveInput();
                UpdateAttackInput();
                break;
        }
    }

    private Vector3 lastInputDir = Vector3.zero;
    private void UpdateMoveInput()
    {
        Vector3 inputDir = Vector3.zero;
        if (canControl)
        {
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            inputDir = new Vector3(h, 0, v);
        }

        // 失去控制权限后仍需发送一次零方向，让服务端停下；持续为零才跳过重复发送。
        if (inputDir == Vector3.zero && lastInputDir == Vector3.zero)
            return;
        lastInputDir = inputDir;
        float cameraEulerAngleY = Camera.main.transform.eulerAngles.y;
        mainController.SendInputMoveDirServerRpc(Quaternion.Euler(0, cameraEulerAngleY, 0) * inputDir);
    }

    private void UpdateJumpInput()
    {
        if (!canControl)
            return;
        if (Input.GetKeyDown(KeyCode.Space))
        {
            mainController.SendJumpInputServerRpc();
        }
    }

    private bool lastAttackInput = false;
    private void UpdateAttackInput()
    {
        if (!canControl)
        {
            if (lastAttackInput)
            {
                SetAttackInput(false);
            }

            return;
        }

        if (Input.GetMouseButtonDown(0))
        {
            SetAttackInput(true);
        }
        else if (Input.GetMouseButtonUp(0))
        {
            SetAttackInput(false);
        }
    }

    private void SetAttackInput(bool value)
    {
        mainController.SendAttackInputServerRpc(value);
        lastAttackInput = value;
    }

    #endregion

}
