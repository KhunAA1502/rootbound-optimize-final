using UnityEngine;

public enum PlayerActionState
{
    Normal,     // เดิน, วิ่ง, ยืนปกติ
    Dashing,    // กำลังพุ่งตัว
    Climbing,   // กำลังปีนบันได
    Injured,    // เล่นท่า Injured จนจบ
    Falldown,   // เล่น Falldown แล้วรอ 1 วินาที และเล่น Getup จนจบ
    Dead        // ตาย / รอเกิดใหม่
}
