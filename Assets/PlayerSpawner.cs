using UnityEngine;

public class PlayerSpawner : MonoBehaviour
{
    [Header("Player")]
    public Transform player;


    [Header("Spawn Points")]
    public Transform spawnPoint1;
    public Transform spawnPoint2;
    public Transform spawnPoint3;
    public Transform spawnPoint4;


    void Start()
    {
        if (UdpNetworkClient.Instance != null && UdpNetworkClient.Instance.IsSpectating)
        {
            if (player != null) player.gameObject.SetActive(false);
            return;
        }
        SpawnPlayer();
    }


    void SpawnPlayer()
    {
        // NetworkManagerが存在するか確認
        if (UdpNetworkClient.Instance == null)
        {
            Debug.LogError(
                "UdpNetworkClientが存在しません"
            );

            return;
        }


        int playerId =
            UdpNetworkClient.Instance.IsOfflineTest ? 1 : UdpNetworkClient.Instance.PlayerId;


        Debug.Log(
            $"自分のPlayerID: {playerId}"
        );


        Transform spawnPoint = null;


        switch (playerId)
        {
            case 1:
                spawnPoint = spawnPoint1;
                break;

            case 2:
                spawnPoint = spawnPoint2;
                break;

            case 3:
                spawnPoint = spawnPoint3 != null ? spawnPoint3 : spawnPoint1;
                break;

            case 4:
                spawnPoint = spawnPoint4 != null ? spawnPoint4 : spawnPoint2;
                break;

            default:

                Debug.LogError(
                    $"不正なPlayerIDです: {playerId}"
                );

                return;
        }


        if (spawnPoint == null)
        {
            Debug.LogError(
                $"Player{playerId}のSpawnPointが設定されていません"
            );

            return;
        }


        if (player == null)
        {
            Debug.LogError(
                "Playerが設定されていません"
            );

            return;
        }


        /*
         * CharacterControllerが有効な状態で
         * Transformを直接変更すると、
         * 場合によっては位置がおかしくなることがあるので
         * 一度無効にする。
         */
        CharacterController controller =
            player.GetComponent<CharacterController>();


        if (controller != null)
        {
            controller.enabled = false;
        }


        // 位置と向きをSpawnPointに合わせる
        player.SetPositionAndRotation(
            // IDs 1/3 are blue; 2/4 are red. Spawn partners beside their team base.
            spawnPoint.position + ((playerId == 3 && spawnPoint3 == null) || (playerId == 4 && spawnPoint4 == null) ? spawnPoint.right * 2f : Vector3.zero),
            spawnPoint.rotation
        );


        if (controller != null)
        {
            controller.enabled = true;
        }


        PlayerAvatar.Attach(player, true);
        if (player.GetComponent<PlayerWeaponHUD>() == null)
            player.gameObject.AddComponent<PlayerWeaponHUD>();
        if (player.GetComponent<PlayerHealthBar>() == null)
            player.gameObject.AddComponent<PlayerHealthBar>();

        if (UdpNetworkClient.Instance.IsOfflineTest)
        {
            player.gameObject.AddComponent<OfflineTestHUD>();
            return;
        }
        if (player.GetComponent<PlayerReplication>() == null)
            player.gameObject.AddComponent<PlayerReplication>();

        Debug.Log(
            $"Player{playerId}を " +
            $"{spawnPoint.name} にスポーンしました"
        );
    }
}