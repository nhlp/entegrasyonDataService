
with open("wsdl.xml", "r", encoding="utf-8") as f:
    content = f.read()

index = content.find("addInboundOrder")
if index != -1:
    start = max(0, index - 500)
    end = min(len(content), index + 2000)
    print(content[start:end])
else:
    print("Not found")
