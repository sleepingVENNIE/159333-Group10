document.addEventListener("DOMContentLoaded", function () {
    // ===== 全局变量 =====
    const chatWith = document.getElementById("chat-with");
    const chatMessages = document.getElementById("chat-messages");
    const messageInput = document.getElementById("message-input");
    const sendBtn = document.getElementById("send-btn");
    const addBtn = document.getElementById("add-contact-btn");
    const modal = document.getElementById("add-contact-modal");
    const closeBtn = document.querySelector(".close-btn");
    const toggleContactsBtn = document.getElementById('toggle-contacts');
    const contactList = document.querySelector('.contact-list');
    const chatArea = document.querySelector('.chat-area');
    const searchInput = document.getElementById("contact-search-input");
    const addSingleContactBtn = document.getElementById("add-single-contact");
    const createGroupBtn = document.getElementById("create-group");
    const contactsUl = document.getElementById("contacts");
    const addStudentContactBtn = document.getElementById("add-student-contact");
    const addAlumniContactBtn = document.getElementById("add-alumni-contact");

    let currentContactId = null;    // 当前聊天对象 ID
    let currentChatType = null;     // "private" or "group"
    const myUserId = document.body.dataset.userId; // 假设 Razor 渲染当前用户ID

    // ===== 缓存消息，避免切换丢失 =====
    const messageCache = {
        private: {}, // { contactId: [msg...] }
        group: {}    // { groupId: [msg...] }
    };

    // ===== 工具函数：追加消息 =====
    function appendMessage(type, text, senderName) {
        const wrapper = document.createElement("div");
        wrapper.classList.add("message-wrapper", type);

        const nameEl = document.createElement("div");
        nameEl.classList.add("message-name");
        nameEl.textContent = (senderName && senderName.trim()) ? senderName : "我";

        const bubbleEl = document.createElement("div");
        bubbleEl.classList.add("message-text");
        bubbleEl.textContent = text;

        wrapper.appendChild(nameEl);
        wrapper.appendChild(bubbleEl);

        chatMessages.appendChild(wrapper);

        // 🔹 强制浏览器重绘，保证 CSS 生效
        wrapper.style.display = 'none';
        wrapper.offsetHeight;  // 触发重绘
        wrapper.style.display = 'flex';

        chatMessages.scrollTop = chatMessages.scrollHeight;
    }


    // ===== 渲染联系人/群聊列表 =====
    function renderContacts(data) {
        contactsUl.innerHTML = "";
        data.forEach(item => {
            const li = document.createElement("li");
            li.dataset.id = item.id;
            li.dataset.name = item.name;
            li.dataset.type = item.type; // "private" or "group"
            li.textContent = (item.type === "group" ? "👥 " : "👤 ") + item.name;

            li.addEventListener("click", () => {
                document.querySelector("#contacts li.active")?.classList.remove("active");
                li.classList.add("active");
                chatWith.textContent = li.dataset.name;

                currentContactId = li.dataset.id;
                currentChatType = li.dataset.type;

                fetchHistoryMessages(currentContactId, currentChatType);

                if (window.innerWidth <= 768) {
                    contactList.classList.remove('show');
                }
            });

            contactsUl.appendChild(li);
        });
    }

    // ===== 拉取历史消息 =====
    function fetchHistoryMessages(id, type) {
        if (messageCache[type][id]) {
            // 已有缓存
            chatMessages.innerHTML = "";
            messageCache[type][id].forEach(msg => {
                appendMessage(msg.type, msg.content, msg.senderName);
            });
            return;
        }

        const url = type === "private"
            ? `/api/chat/private/${id}`
            : `/api/chat/group/${id}`;

        fetch(url)
            .then(res => res.json())
            .then(data => {
                chatMessages.innerHTML = "";
                messageCache[type][id] = [];
                data.forEach(msg => {
                    const typeTag = msg.senderId === myUserId ? "sent" : "received";
                    appendMessage(typeTag, msg.content, msg.senderName || "对方");
                    messageCache[type][id].push({
                        type: typeTag,
                        content: msg.content,
                        senderName: msg.senderName
                    });
                });
            })
            .catch(err => {
                console.error("加载消息失败:", err);
                chatMessages.innerHTML = "<p>加载消息失败</p>";
            });
    }

    // ===== 发送消息 =====
    function sendMessage() {
        const text = messageInput.value.trim();
        if (!text || !currentContactId || !currentChatType) return;

        const url = currentChatType === "private"
            ? `/api/chat/private/${currentContactId}/send`
            : `/api/chat/group/${currentContactId}/send`;

        fetch(url, {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ content: text })
        })
            .then(res => res.json())
            .then(msg => {
                appendMessage("sent", msg.content, "我");
                messageInput.value = "";
                messageInput.style.height = "auto";

                if (!messageCache[currentChatType][currentContactId]) {
                    messageCache[currentChatType][currentContactId] = [];
                }
                messageCache[currentChatType][currentContactId].push({
                    type: "sent",
                    content: msg.content,
                    senderName: "我"
                });
            })
            .catch(err => console.error("发送失败:", err));
    }

    sendBtn.addEventListener("click", sendMessage);
    messageInput.addEventListener("keydown", e => {
        if (e.key === "Enter" && !e.shiftKey) {
            e.preventDefault();
            sendMessage();
        }
    });

    // ===== 弹窗控制 =====
    function openModal() {
        if (window.innerWidth <= 768) contactList.classList.remove('show');
        modal.classList.add('open');
        modal.classList.remove('hidden');
    }
    function closeModal() {
        modal.classList.remove('open');
        modal.classList.add('hidden');
    }
    addBtn.addEventListener('click', e => { e.stopPropagation(); openModal(); });
    closeBtn.addEventListener('click', e => { e.stopPropagation(); closeModal(); });
    modal.addEventListener('click', e => { if (e.target === modal) closeModal(); });
    document.addEventListener('keydown', e => { if (e.key === 'Escape' && modal.classList.contains('open')) closeModal(); });

    // ===== 搜索联系人 =====
    searchInput.addEventListener("input", function () {
        const query = this.value.toLowerCase();
        document.querySelectorAll("#contacts li").forEach(item => {
            const name = item.textContent.toLowerCase();
            item.style.display = name.includes(query) ? "" : "none";
        });
    });

    // ===== 跳转按钮 =====
    addStudentContactBtn.addEventListener("click", () => window.location.href = "/Students/Index");
    addAlumniContactBtn.addEventListener("click", () => window.location.href = "/Alumni/Index");
    addSingleContactBtn.addEventListener("click", () => window.location.href = "/Alumni/Search");
    createGroupBtn.addEventListener("click", () => window.location.href = "/Group/Create");

    // ===== 窄屏联系人切换 =====
    toggleContactsBtn.addEventListener('click', e => { e.stopPropagation(); contactList.classList.toggle('show'); });
    chatArea.addEventListener('click', () => {
        if (window.innerWidth <= 768 && contactList.classList.contains('show')) contactList.classList.remove('show');
    });

    // ===== 输入框自适应 =====
    messageInput.addEventListener("input", function () {
        this.style.height = "auto";
        this.style.height = Math.min(this.scrollHeight, 120) + "px";
    });

    // ===== 初始化加载联系人（例子：前端写死数据，你可以换成 fetch('/api/contacts')）=====
    renderContacts([
        { id: "user123", name: "Alice", type: "private" },
        { id: "user456", name: "Bob", type: "private" },
        { id: "group1", name: "班级群聊", type: "group" }
    ]);
});
