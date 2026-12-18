using System;
using UnityEngine;
using System.Globalization; 
using UnityEngine.Android;


public class BirthdayDiscount : MonoBehaviour
{
  
    public static bool IsBirthdayActive (string birthdateStr, int lastRedeemedYear, out int activeBirthdayYear)

    {
        activeBirthdayYear = 0;
        if (string.IsNullOrEmpty(birthdateStr)) return false;

        string[] validFormats = { "dd-MM-yyyy", "d-M-yyyy" };
        if(!DateTime.TryParseExact(birthdateStr.Trim(), validFormats, CultureInfo.InvariantCulture,DateTimeStyles.None, out DateTime parsedBirthdate))

        {
            return false;



        }

        DateTime today= DateTime.Today;

        int[] yearsToCheck = { today.Year, today.Year - 1 };
        foreach (int year in yearsToCheck)
        {
            int day = Math.Min(parsedBirthdate.Day, DateTime.DaysInMonth(year, parsedBirthdate.Month));
            DateTime birthdayThisCycle = new DateTime(year, parsedBirthdate.Month, day);
            DateTime expirationDate = birthdayThisCycle.AddDays(6);

            if (today>= birthdayThisCycle && today <=expirationDate)

            {
                if (lastRedeemedYear<year)
                {
                    activeBirthdayYear = year;
                    return true;


                }

            }

        }
        return false;


    }
  
}
