using System.Collections.Generic;
using System.Linq;
namespace Atm {
public enum Role { None, Client, Collector, Admin }
public class Account {
  public string Pin = "1234"; public decimal Balance = 50000;
  public bool Debit(decimal sum) { if (sum > Balance) return false; Balance -= sum; return true; }
}
public class CashCassette {
  public decimal Amount = 100000;
  public void Refill() { Amount = 100000; }
  public decimal TakeAll() { var sum = Amount; Amount = 0; return sum; }
}
public class Withdrawal {
  public List<int> Notes = new List<int>();
  public decimal ComputeTotal() { return Notes.Sum(); }
}
public class AtmController {
  public const int Limit = 20000, Bill = 500;
  public readonly Account Account = new Account();
  public readonly CashCassette Cassette = new CashCassette();
  public readonly Withdrawal Order = new Withdrawal();
  public Role Role { get; private set; }
  public bool BalanceChecked, Choosing, Opened, Repaired;
  int attempts, operations;
  public bool Blocked { get { return attempts >= 3; } }
  public bool CheckPin(string pin) {
    if (pin == "7777") Role = Role.Admin;
    else if (pin == "9999" && Opened) Role = Role.Collector;
    else if (pin == Account.Pin && !Blocked) { Role = Role.Client; attempts = 0; }
    else { if (!Blocked) attempts++; return false; }
    return true;
  }
  public bool AddNote(int value) {
    if (Role != Role.Client || Order.ComputeTotal() + value > Limit) return false;
    Order.Notes.Add(value); return true;
  }
  public bool RemoveNote(int i) { if (i < 0 || i >= Order.Notes.Count) return false; Order.Notes.RemoveAt(i); return true; }
  bool Done() { Order.Notes.Clear(); operations++; return true; }
  public bool Withdraw() {
    var sum = Order.ComputeTotal();
    if (Role != Role.Client || sum == 0 || sum > Cassette.Amount || !Account.Debit(sum)) return false;
    Cassette.Amount -= sum; return Done();
  }
  public bool Deposit() {
    var sum = Order.ComputeTotal();
    if (Role != Role.Client || sum == 0) return false;
    Account.Balance += sum; Cassette.Amount += sum; return Done();
  }
  public bool Transfer() {
    var sum = Order.ComputeTotal();
    return Role == Role.Client && sum > 0 && Account.Debit(sum) && Done();
  }
  public bool PayBill() { return Role == Role.Client && Account.Debit(Bill) && Done(); }
  public string Monitoring() {
    return "Наличные: " + Cassette.Amount + " руб.\nОпераций: " + operations + "\nКорпус: " + (Opened ? "открыт" : "закрыт") + "\nКарта клиента: " + (Blocked ? "заблокирована" : "активна");
  }
  public void Eject() { Role = Role.None; BalanceChecked = Choosing = false; Order.Notes.Clear(); }
}
}
