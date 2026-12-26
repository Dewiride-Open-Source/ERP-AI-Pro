const isoDayInIndia = new Intl.DateTimeFormat("en-CA", {
  timeZone: "Asia/Kolkata",
  year: "numeric",
  month: "2-digit",
  day: "2-digit",
});

// The company's day is India's, whatever the time zone of the machine the tests run on.
export function dayInIndia(daysFromToday = 0): string {
  return isoDayInIndia.format(new Date(Date.now() + daysFromToday * 86_400_000));
}
