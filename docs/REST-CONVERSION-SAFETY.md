# REST conversion behavior

Call uses System.Text.Json to check REST requests and preserve each original JSON value. Newtonsoft.Json converts each value to the target's declared type. Server calls pass objects without a JSON round trip.

## Extreme nesting limitation

Conversion of deeply nested objects can exhaust the process stack. Call does not guarantee safe conversion at arbitrary nesting depth. Available process resources and the JSON libraries constrain conversion. Call does not impose a separate numeric depth cap.

Use the declared target types and check the intended consumer workload before use. The existing diagnostic, dispatch, and Throw/Return contracts apply.
