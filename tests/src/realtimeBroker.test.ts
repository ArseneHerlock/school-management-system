import { describe, it, expect, beforeEach, vi } from "vitest";
import {
  subscribeRealtimeEvents,
  publishRealtimeMutation,
  clearAllRealtimeListeners,
  RealtimeMutationEvent,
} from "./realtimeBroker";

describe("TC-RT: Real-time In-Memory Pub/Sub Broker Suite", () => {
  beforeEach(() => {
    clearAllRealtimeListeners();
  });

  it("TC-RT-001: should dispatch published events to registered listeners", () => {
    const receivedEvents: RealtimeMutationEvent[] = [];
    const unsubscribe = subscribeRealtimeEvents((event) => {
      receivedEvents.push(event);
    });

    const testEvent: RealtimeMutationEvent = {
      type: "MUTATION",
      service: "attendance",
      method: "POST",
      endpoint: "/api/DiemDanh",
      timestamp: new Date().toISOString(),
      payload: { studentId: "HS-01" },
    };

    publishRealtimeMutation(testEvent);

    expect(receivedEvents).toHaveLength(1);
    expect(receivedEvents[0]).toEqual(testEvent);

    unsubscribe();
  });

  it("TC-RT-002: should stop receiving events after unsubscribing", () => {
    let callCount = 0;
    const unsubscribe = subscribeRealtimeEvents(() => {
      callCount++;
    });

    publishRealtimeMutation({
      type: "MUTATION",
      service: "billing",
      method: "POST",
      endpoint: "/api/billing",
      timestamp: new Date().toISOString(),
    });
    expect(callCount).toBe(1);

    unsubscribe();

    publishRealtimeMutation({
      type: "MUTATION",
      service: "billing",
      method: "POST",
      endpoint: "/api/billing",
      timestamp: new Date().toISOString(),
    });
    expect(callCount).toBe(1); // Did not increase
  });

  it("TC-RT-003: should isolate exceptions thrown inside a listener so other listeners still execute", () => {
    const goodListener = vi.fn();
    const badListener = vi.fn().mockImplementation(() => {
      throw new Error("Fatal listener crash!");
    });

    subscribeRealtimeEvents(badListener);
    subscribeRealtimeEvents(goodListener);

    const event: RealtimeMutationEvent = {
      type: "MUTATION",
      service: "health",
      method: "PUT",
      endpoint: "/api/health",
      timestamp: new Date().toISOString(),
    };

    // Should not throw to caller
    expect(() => publishRealtimeMutation(event)).not.toThrow();

    expect(badListener).toHaveBeenCalledWith(event);
    expect(goodListener).toHaveBeenCalledWith(event);
  });
});
