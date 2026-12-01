
import { useState } from "react";
import { format } from "date-fns";
import { CalendarIcon } from "lucide-react";

import { cn } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { Calendar } from "@/components/ui/calendar";
import {
  Popover,
  PopoverContent,
  PopoverTrigger,
} from "@/components/ui/popover";
import { ScrollArea, ScrollBar } from "@/components/ui/scroll-area";

type TimeType = "hour" | "minute" | "ampm";

const HOURS = Array.from({ length: 12 }, (_, i) => 12 - i);
const MINUTES = Array.from({ length: 12 }, (_, i) => i * 5);
const PERIODS = ["AM", "PM"] as const;

export function DateTimePicker(date: Date | undefined, setDate: (date: Date | undefined) => void) {
  const [isOpen, setIsOpen] = useState(false);

  const handleTimeChange = (type: TimeType, value: string) => {
    const newDate = date ? new Date(date) : new Date();

    switch (type) {
      case "hour": {
        const hour = Number(value) % 12;
        newDate.setHours(hour + (newDate.getHours() >= 12 ? 12 : 0));
        break;
      }

      case "minute":
        newDate.setMinutes(Number(value));
        break;

      case "ampm": {
        const currentHour = newDate.getHours();
        const isPM = value === "PM";

        if (isPM && currentHour < 12) {
          newDate.setHours(currentHour + 12);
        } else if (!isPM && currentHour >= 12) {
          newDate.setHours(currentHour - 12);
        }
        break;
      }
    }

    setDate(newDate);
  };

  const selectedHour = date ? date.getHours() % 12 || 12 : null;
  const selectedMinute = date?.getMinutes();
  const selectedPeriod = date
    ? date.getHours() >= 12
      ? "PM"
      : "AM"
    : null;

  return (
    <Popover open={isOpen} onOpenChange={setIsOpen}>
    <PopoverTrigger
  render={
    <Button
      variant="outline"
      className={cn(
        "w-full justify-start text-left font-normal",
        !date && "text-muted-foreground"
      )}
    >
      <CalendarIcon className="mr-2 size-4" />
      {date ? format(date, "MM/dd/yyyy hh:mm aa") : "MM/DD/YYYY hh:mm aa"}
    </Button>
  }
/>

      <PopoverContent className="w-auto p-0" align="start">
        <div className="flex flex-col sm:flex-row">
          <Calendar
            mode="single"
            selected={date}
            onSelect={setDate}
            
          />

          <div className="flex h-[300px] divide-y sm:flex-row sm:divide-x sm:divide-y-0">
            {/* Hours */}
            <ScrollArea className="w-16">
              <div className="flex p-2 sm:flex-col">
                {HOURS.map((hour) => (
                  <Button
                    key={hour}
                    size="icon"
                    variant={selectedHour === hour ? "default" : "ghost"}
                    className="aspect-square shrink-0 sm:w-full"
                    onClick={() => handleTimeChange("hour", String(hour))}
                  >
                    {hour}
                  </Button>
                ))}
              </div>
              <ScrollBar orientation="horizontal" className="sm:hidden" />
            </ScrollArea>

            {/* Minutes */}
            <ScrollArea className="w-16">
              <div className="flex p-2 sm:flex-col">
                {MINUTES.map((minute) => (
                  <Button
                    key={minute}
                    size="icon"
                    variant={
                      selectedMinute === minute ? "default" : "ghost"
                    }
                    className="aspect-square shrink-0 sm:w-full"
                    onClick={() =>
                      handleTimeChange("minute", String(minute))
                    }
                  >
                    {String(minute).padStart(2, "0")}
                  </Button>
                ))}
              </div>
              <ScrollBar orientation="horizontal" className="sm:hidden" />
            </ScrollArea>

            {/* AM / PM */}
            <ScrollArea className="w-16">
              <div className="flex p-2 sm:flex-col">
                {PERIODS.map((period) => (
                  <Button
                    key={period}
                    size="icon"
                    variant={
                      selectedPeriod === period ? "default" : "ghost"
                    }
                    className="aspect-square shrink-0 sm:w-full"
                    onClick={() => handleTimeChange("ampm", period)}
                  >
                    {period}
                  </Button>
                ))}
              </div>
            </ScrollArea>
          </div>
        </div>
      </PopoverContent>
    </Popover>
  );
}
