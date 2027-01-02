---
title: Getting started
weight: 20
---

Getting started with FastSerializer is really easy!

## Serialize and deserialize a model

```csharp
using CathodeAnode.FastSerializer;
using UnityEngine;

[FastSerializable]
public partial class UserRecord
{
    public string Name = "";
    public int Id;
}

public sealed class Example : MonoBehaviour
{
    private void Start()
    {
        // Create the record
        UserRecord record = new UserRecord { Name = "Joe", Id = 7 };

        // Serialize the record
        byte[] bytes = FastSerializer.SerializeToArray(record);

        // Deserialize the record
        UserRecord restored = FastSerializer.Deserialize<UserRecord>(bytes);

        // Log the deserialized data.
        // Will output as "Joe 7"
        Debug.Log($"{restored.Name} {restored.Id}");
    }
}
```

**Important note**:
- You must make the serializable struct/class a `partial` to let the code generator add new members.

---

That's it to get started and is probably enough for most use cases.
